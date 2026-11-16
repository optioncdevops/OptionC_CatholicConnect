namespace CatholicConnect.Parish.Application.Tests.Services.AuditReport
{
    /// <summary>
    /// Tests for <see cref="AuditReportService"/>: the report passes the query on and answers the rows, refuses a request without a user without a database
    /// call, logs a failure with its template, refuses a null query.
    /// </summary>
    public class AuditReportServiceTests
    {
        private readonly FakeAuditReportRepository _repository = new();
        private readonly RecordingLogger<AuditReportService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private AuditReportService Service(UserContextData? user = null)
        {
            return new AuditReportService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The report passes the query on and answers the rows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetYearlyAsync_Rows_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024 };

            var result = await Service().GetYearlyAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Rows, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetYearlyAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetYearlyAsync(new AuditReportQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedArgument);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetYearlyAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetYearlyAsync(new AuditReportQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetAuditReportFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A null query is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetYearlyAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetYearlyAsync(null!));
        }
    }
}
