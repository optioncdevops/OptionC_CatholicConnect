namespace CatholicConnect.Parish.Application.Tests.Services.MyHousehold
{
    /// <summary>
    /// Tests for <see cref="MyHouseholdService"/>: the summary (a household, no household), the families (the head, a member who is not the head), the
    /// unauthenticated refusal and the exception path, each with its status code and message.
    /// </summary>
    public class MyHouseholdServiceTests
    {
        private readonly FakeMyHouseholdRepository _repository = new();

        private MyHouseholdService Service(UserContextData? user = null)
        {
            return new MyHouseholdService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MyHouseholdService>.Instance);
        }

        [Fact]
        public async Task GetMyHouseholdAsync_Household_ReturnsSuccessWithTheHousehold()
        {
            _repository.Summary = new MyHouseholdResult { Id = 41, Code = "HH0001", Name = "Nelson", FamilyCount = 2, IsHead = true };

            var result = await Service().GetMyHouseholdAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
            Assert.Equal([nameof(IMyHouseholdRepository.GetSummaryAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetMyHouseholdAsync_NoHousehold_ReturnsSuccessWithNoData()
        {
            var result = await Service().GetMyHouseholdAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetMyHouseholdFamiliesAsync_Head_ReturnsSuccessWithTheFamilies()
        {
            _repository.Families = new MyHouseholdFamiliesResult { IsHead = true, Families = [new MyHouseholdFamilyResult { Id = 208, IsOwnFamily = true }], Members = [new MyHouseholdMemberResult { Id = 1, FamilyId = 208 }] };

            var result = await Service().GetMyHouseholdFamiliesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Families, result.ResultData);
            Assert.Equal([nameof(IMyHouseholdRepository.GetFamiliesAsync)], _repository.Calls);
        }

        [Fact]
        public async Task GetMyHouseholdFamiliesAsync_NotHead_ReturnsForbiddenWithoutData()
        {
            _repository.Families = new MyHouseholdFamiliesResult { IsHead = false };

            var result = await Service().GetMyHouseholdFamiliesAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.MyHouseholdNotHead, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task Reads_NoUser_ReturnUnAuthorizedWithoutARepositoryCall()
        {
            var service = Service(TestUsers.Anonymous());

            var summary = await service.GetMyHouseholdAsync();
            var families = await service.GetMyHouseholdFamiliesAsync();

            Assert.All([summary, families], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All([summary, families], result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var summary = await Service().GetMyHouseholdAsync();
            var families = await Service().GetMyHouseholdFamiliesAsync();

            Assert.All([summary, families], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All([summary, families], result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }

    /// <summary>
    /// Fake <see cref="IMyHouseholdRepository"/> for the service tests: records the calls, returns the configured rows or throws.
    /// </summary>
    public sealed class FakeMyHouseholdRepository: IMyHouseholdRepository
    {
        /// <summary>Gets or sets the household GetSummaryAsync returns, or null.</summary>
        public MyHouseholdResult? Summary { get; set; }

        /// <summary>Gets or sets what GetFamiliesAsync returns.</summary>
        public MyHouseholdFamiliesResult Families { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetSummaryAsync and returns the configured household, or throws.</summary>
        /// <returns>The configured household.</returns>
        /// <exception cref="InvalidOperationException">When Throws is set.</exception>
        public Task<MyHouseholdResult?> GetSummaryAsync()
        {
            Calls.Add(nameof(GetSummaryAsync));
            return Throws ? throw new InvalidOperationException(nameof(GetSummaryAsync)) : Task.FromResult(Summary);
        }

        /// <summary>Records GetFamiliesAsync and returns the configured families, or throws.</summary>
        /// <returns>The configured families.</returns>
        /// <exception cref="InvalidOperationException">When Throws is set.</exception>
        public Task<MyHouseholdFamiliesResult> GetFamiliesAsync()
        {
            Calls.Add(nameof(GetFamiliesAsync));
            return Throws ? throw new InvalidOperationException(nameof(GetFamiliesAsync)) : Task.FromResult(Families);
        }
    }
}
