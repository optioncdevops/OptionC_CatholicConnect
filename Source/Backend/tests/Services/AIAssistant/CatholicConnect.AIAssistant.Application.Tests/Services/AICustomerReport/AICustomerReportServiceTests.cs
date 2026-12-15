namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerReport
{
    /// <summary>
    /// Tests for <see cref="AICustomerReportService"/>, the AI Customer Report page: the range of days becomes a start of day and an exclusive end (the last day is included), the page and its totals come back as
    /// they were read, no user answers 401 and a failure answers 500.
    /// </summary>
    public class AICustomerReportServiceTests
    {
        private readonly FakeAICustomerReportRepository _repository = new();
        private readonly CapturingLogger<AICustomerReportService> _logger = new();

        private AICustomerReportService Service(UserContextData? user = null)
        {
            return new AICustomerReportService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The report answers 200 with the page and its totals, and the filters reach the repository unchanged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReportAsync_ReturnsThePageAndTheTotals()
        {
            var result = await Service().GetAICustomerReportAsync(new AICustomerReportQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 31), TenantType = 2, IsEnabled = true, Usage = 1, Search = "St", SortBy = "Requests" });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            var page = Assert.IsType<AICustomerReportPageResult>(result.ResultData);
            Assert.Same(_repository.Page, page);
            Assert.Equal(4, page.Totals.Requests);
            Assert.Equal((2, true, 1, "St", "Requests"), (_repository.Query!.TenantType, _repository.Query.IsEnabled, _repository.Query.Usage, _repository.Query.Search, _repository.Query.SortBy));
        }

        /// <summary>
        /// The first day starts at midnight and the end is the midnight after the last day, so the whole last day is counted (a time of day on either end is dropped).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReportAsync_RangeBecomesStartOfDayAndExclusiveEnd()
        {
            await Service().GetAICustomerReportAsync(new AICustomerReportQueryDTO { DateFrom = new DateTime(2026, 3, 10, 15, 30, 0), DateTo = new DateTime(2026, 3, 12, 8, 0, 0) });

            Assert.Equal(new DateTime(2026, 3, 10), _repository.Query!.DateFrom);
            Assert.Equal(new DateTime(2026, 3, 13), _repository.Query.DateTo);
        }

        /// <summary>
        /// A request with no signed-in user answers 401 and reads nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReportAsync_NoUser_Answers401AndReadsNothing()
        {
            var result = await Service(TestUsers.Anonymous()).GetAICustomerReportAsync(new AICustomerReportQueryDTO());

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage));
            Assert.Null(_repository.Query);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and is logged once.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReportAsync_RepositoryThrows_Answers500AndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetAICustomerReportAsync(new AICustomerReportQueryDTO());

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Single(_logger.Entries);
        }

        /// <summary>
        /// A missing query is a programming error, not a service answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReportAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAICustomerReportAsync(null!));
        }
    }
}
