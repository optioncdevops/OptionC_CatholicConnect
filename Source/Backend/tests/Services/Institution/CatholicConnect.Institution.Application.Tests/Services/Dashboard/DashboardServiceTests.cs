namespace CatholicConnect.Institution.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardService"/> (IN3-7): the counts, the request without an institution and the exception path.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();

        [Fact]
        public async Task GetDashboard_AnswersTheCounts()
        {
            var result = await new DashboardService(_repository, TestData.Token(14, 2), NullLogger<DashboardService>.Instance).GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Counts, result.ResultData);
        }

        [Fact]
        public async Task GetDashboard_ChoiceToken_AnswersUnAuthorized()
        {
            var result = await new DashboardService(_repository, TestData.Token(0, 0), NullLogger<DashboardService>.Instance).GetDashboardAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetDashboard_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await new DashboardService(_repository, TestData.Token(14, 1), NullLogger<DashboardService>.Instance).GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
