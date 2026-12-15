namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ReadingPlanService"/>: both methods answer UnAuthorized without a user and InternalServerError (logged) when the repository throws; the plan passes
    /// through; the toggle maps every outcome of the procedure to a status and a catalog message.
    /// </summary>
    public class ReadingPlanServiceTests
    {
        private readonly FakeReadingPlanRepository _repository = new();
        private readonly RecordingLogger<ReadingPlanService> _logger = new();

        /// <summary>Both methods of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Check"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ReadingPlanService Service(UserContextData? user = null)
        {
            return new ReadingPlanService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(ReadingPlanService service, string method)
        {
            return method == "Get" ? service.GetPlanAsync() : service.CheckItemAsync(new ReadingPlanItemDTO { Id = 1, Position = 1 });
        }

        /// <summary>Every method answers UnAuthorized without a user and touches no data.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WithoutAUser_AnswersUnAuthorized(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError and logs when the repository throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>Every running plan is returned with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPlan_ReturnsEveryRunningPlan()
        {
            var result = await Service().GetPlanAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal([1, 2], Assert.IsType<List<ReadingPlanResult>>(result.ResultData).Select(plan => plan.Id));
        }

        /// <summary>The toggle maps its outcomes: read and unread 200, otherwise 404.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)ReadingPlanOutcome.Read, ErrorCodes.Success, ParishMessages.ReadingPlanItemRead)]
        [InlineData((int)ReadingPlanOutcome.Unread, ErrorCodes.Success, ParishMessages.ReadingPlanItemUnread)]
        [InlineData((int)ReadingPlanOutcome.NotFound, ErrorCodes.NotFound, ParishMessages.ReadingPlanItemNotFound)]
        public async Task CheckItem_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().CheckItemAsync(new ReadingPlanItemDTO { Id = 1, Position = 1 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
