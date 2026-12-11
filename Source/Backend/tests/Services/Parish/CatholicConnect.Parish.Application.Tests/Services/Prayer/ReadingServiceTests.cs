namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="ReadingService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, otherwise the readings with the standard message; and the USCCB sync.
    /// </summary>
    public class ReadingServiceTests
    {
        private readonly FakeReadingRepository _repository = new();
        private readonly FakeUsccbReadingFeed _feed = new();
        private readonly RecordingLogger<ReadingService> _logger = new();

        /// <summary>Builds the service under test with the given sync settings.</summary>
        /// <param name="user">The caller.</param>
        /// <param name="enabled">Whether the sync is on.</param>
        /// <param name="daysAhead">The days after today the sync copies.</param>
        /// <returns>The service.</returns>
        private ReadingService Build(UserContextData user, bool enabled = true, int daysAhead = 2)
        {
            return new ReadingService(_repository, _feed, Options.Create(new ReadingFeedSetting { Enabled = enabled, DaysAhead = daysAhead }), user, _logger);
        }

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await Build(TestUsers.Anonymous()).GetTodayAsync();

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

            var result = await Build(TestUsers.SignedIn()).GetTodayAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A signed-in caller gets the readings with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_ReturnsTheReadings()
        {
            var result = await Build(TestUsers.SignedIn()).GetTodayAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("Luke 1:26-38", Assert.Single(Assert.IsType<TodayReadingsResult>(result.ResultData).Readings).Reference);
        }

        /// <summary>Without a user the readings of a date are refused and no data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetByDate_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await Build(TestUsers.Anonymous()).GetByDateAsync(new ReadingQueryDTO { Date = "2026-12-11" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A signed-in caller gets the day with its title and full text, and the date reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetByDate_ReturnsTheDayWithTheFullText()
        {
            var result = await Build(TestUsers.SignedIn()).GetByDateAsync(new ReadingQueryDTO { Date = "2026-12-11" });

            var day = Assert.IsType<TodayReadingsResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("Friday of the Second Week of Advent", day.Title);
            Assert.Equal("Jesus said to the crowds", Assert.Single(day.Readings).Text);
            Assert.Equal("2026-12-11", _repository.LastQuery?.Date);
        }

        /// <summary>A repository failure on a date answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetByDate_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Build(TestUsers.SignedIn()).GetByDateAsync(new ReadingQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries);
        }

        /// <summary>With the sync off nothing is fetched or saved.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Sync_WhenDisabled_DoesNothing()
        {
            var result = await Build(TestUsers.Anonymous(), enabled: false).SyncAsync(CancellationToken.None);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, result.ResultData);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_feed.Dates);
        }

        /// <summary>The sync copies today and the days ahead, skipping a day that was already copied.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Sync_CopiesTheMissingDaysAndSkipsTheCopiedOnes()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            _repository.CopiedDates = [today];

            var result = await Build(TestUsers.Anonymous(), daysAhead: 2).SyncAsync(CancellationToken.None);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, result.ResultData);
            Assert.Equal(2, _feed.Dates.Count);
            Assert.DoesNotContain(today, _feed.Dates);
            Assert.Equal(2, _repository.Saved.Count);
        }

        /// <summary>A day the USCCB page cannot give is left for the next round and nothing is saved for it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Sync_WhenThePageIsUnavailable_SavesNothing()
        {
            _feed.Unavailable = true;

            var result = await Build(TestUsers.Anonymous(), daysAhead: 1).SyncAsync(CancellationToken.None);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, result.ResultData);
            Assert.Empty(_repository.Saved);
        }

        /// <summary>A database failure is logged per day, answered as 500 and never thrown.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Sync_WhenTheRepositoryThrows_LogsAndAnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Build(TestUsers.Anonymous(), daysAhead: 1).SyncAsync(CancellationToken.None);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(2, _logger.Entries.Count);
        }
    }
}
