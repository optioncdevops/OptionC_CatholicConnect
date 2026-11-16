namespace CatholicConnect.Parish.Application.Tests.Services.LiturgyCalendar
{
    /// <summary>
    /// Tests for <see cref="LiturgyCalendarService"/>: the read passes the range on and answers the readings, the unauthenticated refusal without a database call,
    /// the logged exception path with its template and the null query.
    /// </summary>
    public class LiturgyCalendarServiceTests
    {
        private readonly FakeLiturgyCalendarRepository _repository = new();
        private readonly RecordingLogger<LiturgyCalendarService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private LiturgyCalendarService Service(UserContextData? user = null)
        {
            return new LiturgyCalendarService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A one-month query.</summary>
        /// <returns>The query.</returns>
        private static LiturgyCalendarQueryDTO Query()
        {
            return new LiturgyCalendarQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };
        }

        /// <summary>The read passes the query on and answers the readings.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_Range_ReturnsSuccessAndPassesTheQuery()
        {
            var query = Query();

            var result = await Service().GetCalendarAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Readings, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(ILiturgyCalendarRepository.GetReadingsAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A range without readings answers Success with an empty list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_NoReadings_ReturnsSuccessWithAnEmptyList()
        {
            _repository.Readings = [];

            var result = await Service().GetCalendarAsync(Query());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<LiturgyReadingResult>>(result.ResultData));
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetCalendarAsync(Query());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The read answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetCalendarAsync(Query());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.Equal(ParishLogMessages.GetLiturgyCalendarFailed, entry.Template);
            Assert.Equal("Error while reading the liturgy calendar for parish {ParishId}", entry.Template);
            Assert.IsType<InvalidOperationException>(entry.Exception);
        }

        /// <summary>A null query is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCalendarAsync(null!));
            Assert.Empty(_repository.Calls);
        }
    }
}
