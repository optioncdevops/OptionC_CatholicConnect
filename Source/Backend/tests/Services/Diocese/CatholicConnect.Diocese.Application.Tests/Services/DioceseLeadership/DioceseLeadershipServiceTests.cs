namespace CatholicConnect.Diocese.Application.Tests.Services.DioceseLeadership
{
    /// <summary>
    /// Tests for <see cref="DioceseLeadershipService"/>: every outcome of the leadership history with its status code and message, and the failure log.
    /// </summary>
    public class DioceseLeadershipServiceTests
    {
        private readonly FakeDioceseLeadershipRepository _repository = new();
        private readonly RecordingLogger<DioceseLeadershipService> _logger = new();

        private DioceseLeadershipService Service(UserContextData? user = null)
        {
            return new DioceseLeadershipService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The list returns the rows of the repository.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task GetDioceseLeadershipAsync_SignedIn_ReturnsTheRows()
        {
            _repository.Rows = [new DioceseLeadershipResult { Id = 4, RoleKind = (int)DioceseLeadershipRole.Bishop, PersonName = "Bishop", IsCurrent = true }];

            var result = await Service().GetDioceseLeadershipAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Rows, result.ResultData);
        }

        /// <summary>A request without a user is refused before any data is read.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task GetDioceseLeadershipAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseLeadershipAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure is logged and answered as an internal error.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task GetDioceseLeadershipAsync_RepositoryThrows_LogsAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseLeadershipAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == Microsoft.Extensions.Logging.LogLevel.Error && entry.Error is InvalidOperationException);
        }

        /// <summary>A new id is answered as Created with the id.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task AddDioceseLeadershipAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddDioceseLeadershipAsync(new DioceseLeadershipDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        /// <summary>A refusal of the procedure is mapped to its status and message, with no data.</summary>
        /// <param name="status">The code of the procedure.</param>
        /// <param name="expectedCode">The expected status code.</param>
        /// <param name="expectedMessage">The expected message.</param>
        /// <returns>A task that completes when the test ends.</returns>
        [Theory]
        [InlineData(DioceseLeadershipStatus.DatesInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipDatesInvalid)]
        [InlineData(DioceseLeadershipStatus.PeriodOverlaps, ErrorCodes.Conflict, DioceseMessages.LeadershipPeriodOverlaps)]
        [InlineData(DioceseLeadershipStatus.CurrentHolder, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(DioceseLeadershipStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddDioceseLeadershipAsync_RefusedByTheProcedure_MapsToStatusAndMessage(DioceseLeadershipStatus status, int expectedCode, string expectedMessage)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddDioceseLeadershipAsync(new DioceseLeadershipDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused before any data is written.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task AddDioceseLeadershipAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddDioceseLeadershipAsync(new DioceseLeadershipDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure is logged and answered as an internal error.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task AddDioceseLeadershipAsync_RepositoryThrows_LogsAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddDioceseLeadershipAsync(new DioceseLeadershipDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == Microsoft.Extensions.Logging.LogLevel.Error && entry.Error is InvalidOperationException);
        }

        /// <summary>The code of the procedure is mapped to its status and message.</summary>
        /// <param name="status">The code of the procedure.</param>
        /// <param name="expectedCode">The expected status code.</param>
        /// <param name="expectedMessage">The expected message.</param>
        /// <returns>A task that completes when the test ends.</returns>
        [Theory]
        [InlineData(DioceseLeadershipStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DioceseLeadershipStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DioceseLeadershipStatus.DatesInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipDatesInvalid)]
        [InlineData(DioceseLeadershipStatus.PeriodOverlaps, ErrorCodes.Conflict, DioceseMessages.LeadershipPeriodOverlaps)]
        [InlineData(DioceseLeadershipStatus.CurrentHolder, ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipCurrentHolderEdit)]
        public async Task UpdateDioceseLeadershipAsync_ProcedureResult_MapsToStatusAndMessage(DioceseLeadershipStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = (int)status;

            var result = await Service().UpdateDioceseLeadershipAsync(new DioceseLeadershipUpdateDTO { Id = 5 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        /// <summary>An unknown code of the procedure is a save failure.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseLeadershipAsync_UnknownStatus_ReturnsSaveFailed()
        {
            _repository.Status = -77;

            var result = await Service().UpdateDioceseLeadershipAsync(new DioceseLeadershipUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>A request without a user is refused before any data is written.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseLeadershipAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateDioceseLeadershipAsync(new DioceseLeadershipUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure is logged and answered as an internal error.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task UpdateDioceseLeadershipAsync_RepositoryThrows_LogsAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateDioceseLeadershipAsync(new DioceseLeadershipUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == Microsoft.Extensions.Logging.LogLevel.Error && entry.Error is InvalidOperationException);
        }

        /// <summary>The code of the procedure is mapped to its status and message.</summary>
        /// <param name="status">The code of the procedure.</param>
        /// <param name="expectedCode">The expected status code.</param>
        /// <param name="expectedMessage">The expected message.</param>
        /// <returns>A task that completes when the test ends.</returns>
        [Theory]
        [InlineData(DioceseLeadershipStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(DioceseLeadershipStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DioceseLeadershipStatus.CurrentHolder, ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipCurrentHolderDelete)]
        [InlineData(DioceseLeadershipStatus.PeriodOverlaps, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteDioceseLeadershipAsync_ProcedureResult_MapsToStatusAndMessage(DioceseLeadershipStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = (int)status;

            var result = await Service().DeleteDioceseLeadershipAsync(5);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        /// <summary>A request without a user is refused before any data is deleted.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task DeleteDioceseLeadershipAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteDioceseLeadershipAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure is logged and answered as an internal error.</summary>
        /// <returns>A task that completes when the test ends.</returns>
        [Fact]
        public async Task DeleteDioceseLeadershipAsync_RepositoryThrows_LogsAndReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteDioceseLeadershipAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == Microsoft.Extensions.Logging.LogLevel.Error && entry.Error is InvalidOperationException);
        }
    }
}
