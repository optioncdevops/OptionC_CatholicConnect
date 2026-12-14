namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIUsage
{
    /// <summary>
    /// Tests for <see cref="AIUsageService"/>: the inclusive last day of the request becomes the exclusive end the procedure compares with, the page and the totals are returned as the repository
    /// gave them, and the no-user and failure outcomes.
    /// </summary>
    public class AIUsageServiceTests
    {
        private readonly FakeAIUsageRepository _repository = new();
        private readonly CapturingLogger<AIUsageService> _logger = new();

        private AIUsageService Service(UserContextData? user = null)
        {
            return new AIUsageService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The list passes the first day at midnight and the end as midnight after the last day, so the whole last day is included.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIUsageListAsync_Range_ConvertsToAHalfOpenRange()
        {
            var query = new AIUsageQueryDTO { DateFrom = new DateTime(2026, 3, 1, 15, 0, 0), DateTo = new DateTime(2026, 3, 31, 9, 0, 0) };

            var result = await Service().GetAIUsageListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal(new DateTime(2026, 3, 1), _repository.ListQuery!.DateFrom);
            Assert.Equal(new DateTime(2026, 4, 1), _repository.ListQuery.DateTo);
        }

        /// <summary>
        /// A list with no range passes no dates.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIUsageListAsync_NoRange_PassesNoDates()
        {
            await Service().GetAIUsageListAsync(new AIUsageQueryDTO());

            Assert.Null(_repository.ListQuery!.DateFrom);
            Assert.Null(_repository.ListQuery.DateTo);
        }

        /// <summary>
        /// The summary converts the range the same way and returns the page with its totals.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIUsageSummaryAsync_Range_ConvertsAndReturnsThePage()
        {
            var query = new AIUsageSummaryQueryDTO { DateFrom = new DateTime(2026, 2, 1), DateTo = new DateTime(2026, 2, 28) };

            var result = await Service().GetAIUsageSummaryAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Summary, result.ResultData);
            Assert.Equal(new DateTime(2026, 3, 1), _repository.SummaryQuery!.DateTo);
        }

        /// <summary>
        /// A request without a user gets no data from either report.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reports_NoUser_ReturnUnAuthorizedWithoutReadingData()
        {
            var service = Service(TestUsers.Anonymous());

            var list = await service.GetAIUsageListAsync(new AIUsageQueryDTO());
            var summary = await service.GetAIUsageSummaryAsync(new AIUsageSummaryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, list.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, summary.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reports_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var list = await service.GetAIUsageListAsync(new AIUsageQueryDTO());
            var summary = await service.GetAIUsageSummaryAsync(new AIUsageSummaryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, list.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, summary.StatusMessage);
            Assert.DoesNotContain("fake failure", summary.StatusMessage, StringComparison.Ordinal);
            Assert.Equal(2, _logger.Entries.Count);
        }
    }
}
