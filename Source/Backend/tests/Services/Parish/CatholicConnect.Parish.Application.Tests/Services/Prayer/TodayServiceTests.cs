namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="TodayService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, otherwise the Today tab with the standard message.
    /// </summary>
    public class TodayServiceTests
    {
        private readonly FakePrayerDayRepository _repository = new();
        private readonly RecordingLogger<TodayService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new TodayService(_repository, TestUsers.Anonymous(), _logger).GetTodayAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new TodayService(_repository, TestUsers.SignedIn(), _logger).GetTodayAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A signed-in caller gets the Today tab with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_ReturnsTheTab()
        {
            var result = await new TodayService(_repository, TestUsers.SignedIn(), _logger).GetTodayAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var today = Assert.IsType<TodayResult>(result.ResultData);
            Assert.Equal(2, today.BurningCandleCount);
            Assert.Equal("Our Lady of Loreto", today.Saint?.Name);
        }
    }
}
