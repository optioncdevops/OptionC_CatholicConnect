namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardService"/>: the dashboard counts, the signed-in check and the exception path.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();

        private DashboardService Service(UserContextData? user = null)
        {
            return new DashboardService(_repository, user ?? TestUsers.SignedIn(), NullLogger<DashboardService>.Instance);
        }

        [Fact]
        public async Task GetDashboardSummaryAsync_Counts_ReturnsSuccessWithTheSummary()
        {
            _repository.Summary = new DashboardSummaryResult
            {
                Dioceses = new DashboardCountResult { Total = 3, ActiveCustomers = 1, NonCustomers = 1, FormerCustomers = 0, TemporarilyClosed = 1 },
                Parishes = new DashboardCountResult { Total = 10, ActiveCustomers = 4, NonCustomers = 3, FormerCustomers = 2, TemporarilyClosed = 1 }
            };

            var result = await Service().GetDashboardSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetDashboardSummaryAsync_NoUser_ReturnsUnAuthorizedAndReadsNothing()
        {
            var result = await Service(TestUsers.Anonymous()).GetDashboardSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDashboardSummaryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDashboardSummaryAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
