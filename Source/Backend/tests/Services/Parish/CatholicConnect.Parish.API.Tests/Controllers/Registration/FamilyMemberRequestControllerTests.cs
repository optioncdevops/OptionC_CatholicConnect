namespace CatholicConnect.Parish.API.Tests.Controllers.Registration
{
    /// <summary>
    /// Tests for <see cref="FamilyMemberRequestController"/>: the class is protected by the token and the Family Profile feature (301), the two reads are GETs
    /// without parameters on the class feature, the request is a POST on the same feature where read is enough, each action calls its service method once and
    /// maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyMemberRequestControllerTests
    {
        private readonly FakeFamilyMemberRequestService _service = new();

        private FamilyMemberRequestController Controller()
        {
            return new FamilyMemberRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamilyProfileFeature()
        {
            Assert.NotNull(typeof(FamilyMemberRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(FamilyMemberRequestController).GetCustomAttribute<AllowAnonymousAttribute>());
            var access = typeof(FamilyMemberRequestController).GetCustomAttribute<FeatureAccessAttribute>()!;
            Assert.Equal(ParishFeature.FamilyProfile, access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Theory]
        [InlineData(nameof(FamilyMemberRequestController.GetMyFamilyMemberRequests))]
        [InlineData(nameof(FamilyMemberRequestController.GetFamilyMemberRequestOptions))]
        public void Reads_AreGetsWithoutParametersOnTheClassFeature(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyMemberRequestController), action));
            Assert.Empty(typeof(FamilyMemberRequestController).GetMethod(action)!.GetParameters());
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(FamilyMemberRequestController), action));
        }

        [Fact]
        public void AddMyFamilyMemberRequest_IsAPostWhereReadIsEnough()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyMemberRequestController), nameof(FamilyMemberRequestController.AddMyFamilyMemberRequest)));
            var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(FamilyMemberRequestController), nameof(FamilyMemberRequestController.AddMyFamilyMemberRequest)));
            Assert.Equal(ParishFeature.FamilyProfile, access.Feature);
            Assert.True(access.ReadIsEnough);
        }

        [Fact]
        public async Task GetMyFamilyMemberRequests_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyFamilyMemberRequests();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyMemberRequestService.GetMyRequestsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyFamilyMemberRequests_ServiceForbids_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishMessages.FamilyMemberRequestNotHead };

            var result = await Controller().GetMyFamilyMemberRequests();

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetFamilyMemberRequestOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetFamilyMemberRequestOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyMemberRequestService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task AddMyFamilyMemberRequest_ServiceCreates_Returns201WithTheInput()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.FamilyMemberRequestSubmitted };
            var input = new FamilyMemberProfileDTO { FirstName = "Anna", LastName = "Nelson" };

            var result = await Controller().AddMyFamilyMemberRequest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyMemberRequestService.AddRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastInput);
        }

        [Fact]
        public async Task AddMyFamilyMemberRequest_ServiceConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.FamilyMemberRequestPersonExists };

            var result = await Controller().AddMyFamilyMemberRequest(new FamilyMemberProfileDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }

    /// <summary>
    /// Fake <see cref="IFamilyMemberRequestService"/> for the controller tests: records the calls and the input and returns one configured answer.
    /// </summary>
    public sealed class FakeFamilyMemberRequestService: IFamilyMemberRequestService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the input of the last AddRequestAsync call, or null.</summary>
        public FamilyMemberProfileDTO? LastInput { get; private set; }

        /// <summary>Records GetMyRequestsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyRequestsAsync()
        {
            Calls.Add(nameof(GetMyRequestsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            Calls.Add(nameof(GetOptionsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddRequestAsync and its input.</summary>
        /// <param name="input">The person.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRequestAsync(FamilyMemberProfileDTO input)
        {
            Calls.Add(nameof(AddRequestAsync));
            LastInput = input;
            return Task.FromResult(Answer);
        }
    }
}
