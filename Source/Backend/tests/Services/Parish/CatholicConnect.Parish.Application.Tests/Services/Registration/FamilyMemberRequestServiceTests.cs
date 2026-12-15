namespace CatholicConnect.Parish.Application.Tests.Services.Registration
{
    /// <summary>
    /// Tests for <see cref="FamilyMemberRequestService"/>: the requests (the head, a member who is not the head), the lists, every outcome of a request with its
    /// status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class FamilyMemberRequestServiceTests
    {
        private readonly FakeFamilyMemberRequestRepository _repository = new();

        private FamilyMemberRequestService Service(UserContextData? user = null)
        {
            return new FamilyMemberRequestService(_repository, user ?? TestUsers.SignedIn(), NullLogger<FamilyMemberRequestService>.Instance);
        }

        [Fact]
        public async Task GetMyRequestsAsync_Head_ReturnsSuccessWithTheRequests()
        {
            _repository.List = new FamilyMemberRequestListResult { IsHead = true, Requests = [new FamilyMemberRequestResult { Id = 7, Status = 1, FirstName = "Anna", LastName = "Nelson" }] };

            var result = await Service().GetMyRequestsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.List.Requests, result.ResultData);
            Assert.Equal([nameof(IFamilyMemberRequestRepository.GetMyRequestsAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetMyRequestsAsync_NotHead_ReturnsForbiddenWithoutData()
        {
            _repository.List = new FamilyMemberRequestListResult { IsHead = false };

            var result = await Service().GetMyRequestsAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.FamilyMemberRequestNotHead, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal([nameof(IFamilyMemberRequestRepository.GetOptionsAsync)], _repository.Calls);
        }

        [Fact]
        public async Task AddRequestAsync_Saved_ReturnsCreatedAndPassesTheInput()
        {
            _repository.Outcome = 41;
            var input = new FamilyMemberProfileDTO { FirstName = "Anna", LastName = "Nelson" };

            var result = await Service().AddRequestAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.FamilyMemberRequestSubmitted, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData((int)RegistrationSaveStatus.NotFound, ErrorCodes.NotFound, ParishMessages.FamilyMemberRequestNoFamily)]
        [InlineData((int)RegistrationSaveStatus.NotFamilyHead, ErrorCodes.Forbidden, ParishMessages.FamilyMemberRequestNotHead)]
        [InlineData((int)RegistrationSaveStatus.FamilyInactive, ErrorCodes.Conflict, ParishMessages.FamilyInactive)]
        [InlineData((int)RegistrationSaveStatus.PersonExists, ErrorCodes.Conflict, ParishMessages.FamilyMemberRequestPersonExists)]
        [InlineData((int)RegistrationSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.RegistrationEmailExists)]
        [InlineData((int)RegistrationSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ParishSelectionInvalid)]
        [InlineData((int)RegistrationSaveStatus.MemberCountInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddRequestAsync_Refused_MapsTheResultCode(int outcome, int statusCode, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddRequestAsync(new FamilyMemberProfileDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task Actions_NoUser_ReturnUnAuthorizedWithoutARepositoryCall()
        {
            var service = Service(TestUsers.Anonymous());

            var requests = await service.GetMyRequestsAsync();
            var options = await service.GetOptionsAsync();
            var saved = await service.AddRequestAsync(new FamilyMemberProfileDTO());

            Assert.All([requests, options, saved], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All([requests, options, saved], result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task Actions_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var requests = await Service().GetMyRequestsAsync();
            var options = await Service().GetOptionsAsync();
            var saved = await Service().AddRequestAsync(new FamilyMemberProfileDTO());

            Assert.All([requests, options, saved], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All([requests, options, saved], result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }

    /// <summary>
    /// Fake <see cref="IFamilyMemberRequestRepository"/> for the service tests: records the calls and the input, returns the configured rows or throws.
    /// </summary>
    public sealed class FakeFamilyMemberRequestRepository: IFamilyMemberRequestRepository
    {
        /// <summary>Gets or sets what GetMyRequestsAsync returns.</summary>
        public FamilyMemberRequestListResult List { get; set; } = new();

        /// <summary>Gets the lists GetOptionsAsync returns.</summary>
        public FamilyMemberRequestOptionsResult Options { get; } = new();

        /// <summary>Gets or sets the Result of AddRequestAsync.</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the input of the last AddRequestAsync call, or null.</summary>
        public FamilyMemberProfileDTO? LastInput { get; private set; }

        /// <summary>Records GetMyRequestsAsync and returns the configured list, or throws.</summary>
        /// <returns>The configured list.</returns>
        /// <exception cref="InvalidOperationException">When Throws is set.</exception>
        public Task<FamilyMemberRequestListResult> GetMyRequestsAsync()
        {
            Calls.Add(nameof(GetMyRequestsAsync));
            return Throws ? throw new InvalidOperationException(nameof(GetMyRequestsAsync)) : Task.FromResult(List);
        }

        /// <summary>Records GetOptionsAsync and returns the lists, or throws.</summary>
        /// <returns>The lists.</returns>
        /// <exception cref="InvalidOperationException">When Throws is set.</exception>
        public Task<FamilyMemberRequestOptionsResult> GetOptionsAsync()
        {
            Calls.Add(nameof(GetOptionsAsync));
            return Throws ? throw new InvalidOperationException(nameof(GetOptionsAsync)) : Task.FromResult(Options);
        }

        /// <summary>Records AddRequestAsync and its input and returns the configured Result, or throws.</summary>
        /// <param name="input">The person.</param>
        /// <returns>The configured Result.</returns>
        /// <exception cref="InvalidOperationException">When Throws is set.</exception>
        public Task<RegistrationSaveResult> AddRequestAsync(FamilyMemberProfileDTO input)
        {
            Calls.Add(nameof(AddRequestAsync));
            LastInput = input;
            return Throws ? throw new InvalidOperationException(nameof(AddRequestAsync)) : Task.FromResult(new RegistrationSaveResult { Result = Outcome });
        }
    }
}
