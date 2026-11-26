using CatholicConnect.Parish.Infrastructure.Repositories.AuditReport;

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

        /// <summary>The repository takes the parish from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheParishFromTheContext()
        {
            Assert.Contains(typeof(AuditReportRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IAuditReportRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The report sends the context's parish, the two years and the category to the yearly procedure.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetYearly_SendsTheContextsParishTheYearsAndTheCategory()
        {
            var handler = new RecordingDapperHandler();
            var context = new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 5 };

            var rows = await new AuditReportRepository(handler, context).GetYearlyAsync(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024, Category = AuditReportCategory.Matrimonies });

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.AuditReportYearly, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(2020, call.Parameters.Get<int>(Params.AuditReport.FromYear));
            Assert.Equal(2024, call.Parameters.Get<int>(Params.AuditReport.ToYear));
            Assert.Equal((int)AuditReportCategory.Matrimonies, call.Parameters.Get<int>(Params.AuditReport.Category));
            Assert.Empty(rows);
        }

        /// <summary>A null query is refused before any call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetYearly_NullQuery_Throws()
        {
            var handler = new RecordingDapperHandler();

            await Assert.ThrowsAsync<ArgumentNullException>(() => new AuditReportRepository(handler, new UserContextData()).GetYearlyAsync(null!));
            Assert.Empty(handler.Calls);
        }
    }
}
