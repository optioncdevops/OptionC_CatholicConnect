namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: every outcome of GetReportsAsync and ExportReportAsync with its exact status code and message, the scope
    /// taken from the token only (tenant isolation), the row limit and the logging of failures.
    /// </summary>
    public sealed class ReportServiceTests: IDisposable
    {
        private readonly TestReportDefinition _definition = new();
        private readonly FakeReportRepository _repository = new();
        private readonly FakeReportRenderer _renderer = new();
        private readonly RecordingLogger<ReportService> _logger = new();

        private ReportService Service(UserContextData user, int maxRows = 100)
        {
            return new ReportService(new ReportCatalog([_definition]), new ReportParameterBinder(), _gate, _renderer, _repository, user, Options.Create(new ReportSetting { MaxRows = maxRows }), _logger);
        }

        private readonly ReportGate _gate = new(Options.Create(new ReportSetting { MaxConcurrentRenders = 1 }));

        /// <summary>
        /// Releases the gate of the test.
        /// </summary>
        public void Dispose()
        {
            _gate.Dispose();
        }

        private static ReportExportDTO Export(ReportFormat format = ReportFormat.Pdf, bool inline = false)
        {
            return new ReportExportDTO { ReportKey = "Test.Parish", Format = format, Inline = inline, Parameters = new Dictionary<string, string?> { ["FromDate"] = "2026-01-31" } };
        }

        [Fact]
        public async Task GetReportsAsync_UserHasTheScopeClaim_ListsTheReport()
        {
            var result = await Service(TestUsers.SignedIn(0, 15, 0)).GetReportsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var report = Assert.Single(Assert.IsType<List<ReportCatalogResult>>(result.ResultData));
            Assert.Equal("Test.Parish", report.Key);
            Assert.Equal([ReportFormat.Pdf, ReportFormat.Csv], report.Formats);
            Assert.Equal(["FromDate", "Search"], report.Parameters.Select(parameter => parameter.Name));
        }

        [Fact]
        public async Task GetReportsAsync_UserLacksTheScopeClaim_ListsNothing()
        {
            var result = await Service(TestUsers.SignedIn(4, 0, 0)).GetReportsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<ReportCatalogResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetReportsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(new UserContextData()).GetReportsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetReportsAsync_InactiveUser_ReturnsUnAuthorized()
        {
            var user = TestUsers.SignedIn(0, 15, 0);
            user.UserDetails.First().IsActive = false;

            var result = await Service(user).GetReportsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task ExportReportAsync_ValidRequest_ReturnsTheFileNamedAfterTheReport()
        {
            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.StartsWith("Test.Parish_", file.FileName, StringComparison.Ordinal);
            Assert.Equal(ReportFormat.Pdf, Assert.Single(_renderer.Requests).Format);
        }

        [Fact]
        public async Task ExportReportAsync_Inline_SendsNoFileName()
        {
            await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(Export(inline: true), CancellationToken.None);

            Assert.Equal(string.Empty, Assert.Single(_renderer.Requests).FileName);
        }

        [Fact]
        public async Task ExportReportAsync_ValidRequest_TakesTheScopeFromTheTokenAndTypesTheParameters()
        {
            await Service(TestUsers.SignedIn(4, 15, 0)).ExportReportAsync(Export(), CancellationToken.None);

            var query = Assert.Single(_repository.Queries);
            Assert.Equal(ReportScope.Parish, query.Scope);
            Assert.Equal(15, query.ScopeId);
            Assert.Equal(101, query.MaxRows);
            Assert.Equal(new DateTime(2026, 1, 31), query.Values["FromDate"]);
            Assert.Null(query.Values["Search"]);
        }

        [Fact]
        public async Task ExportReportAsync_ParishTokenAsksForADioceseReport_ReturnsForbidden()
        {
            _definition.TestScope = ReportScope.Diocese;

            var result = await Service(TestUsers.SignedIn(4, 15, 0)).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ReportMessages.ReportScopeMissing, result.StatusMessage);
            Assert.Empty(_repository.Queries);
        }

        [Fact]
        public async Task ExportReportAsync_ClientWentAway_ReturnsRequestTimeOutWithoutAnErrorLog()
        {
            using var held = await _gate.EnterAsync(CancellationToken.None);
            using var source = new CancellationTokenSource();
            var export = Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(Export(), source.Token);

            await source.CancelAsync();
            var result = await export;

            Assert.Equal(ErrorCodes.RequestTimeOut, result.StatusCode);
            Assert.Equal(ReportMessages.ReportCancelled, result.StatusMessage);
            Assert.Empty(_repository.Queries);
            Assert.Empty(_logger.Entries);
        }

        [Fact]
        public async Task ExportReportAsync_ScopeSentAsAParameter_IsRefusedAndNeverReachesTheQuery()
        {
            var input = Export();
            input.Parameters["ParishId"] = "999";

            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(input, CancellationToken.None);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The Parameter ParishId Is Not Known For This Report.", result.StatusMessage);
            Assert.Empty(_repository.Queries);
        }

        [Fact]
        public async Task ExportReportAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(new UserContextData()).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Queries);
        }

        [Fact]
        public async Task ExportReportAsync_UnknownKey_ReturnsNotFound()
        {
            var input = Export();
            input.ReportKey = "Missing.Report";

            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(input, CancellationToken.None);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ReportMessages.ReportNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task ExportReportAsync_TokenOfAnotherPortal_ReturnsForbiddenAndLogsAWarning()
        {
            var result = await Service(TestUsers.SignedIn(4, 0, 1047)).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ReportMessages.ReportScopeMissing, result.StatusMessage);
            Assert.Empty(_repository.Queries);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        [Fact]
        public async Task ExportReportAsync_FormatTheReportDoesNotOffer_ReturnsUnprocessableEntity()
        {
            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(Export(ReportFormat.Docx), CancellationToken.None);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ReportMessages.ReportFormatNotAllowed, result.StatusMessage);
            Assert.Empty(_repository.Queries);
        }

        [Fact]
        public async Task ExportReportAsync_RequiredParameterMissing_ReturnsUnprocessableEntityNamingIt()
        {
            var input = Export();
            input.Parameters.Clear();

            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(input, CancellationToken.None);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("From Date Is Required.", result.StatusMessage);
        }

        [Fact]
        public async Task ExportReportAsync_MoreRowsThanTheLimit_ReturnsUnprocessableEntityWithoutRendering()
        {
            var result = await Service(TestUsers.SignedIn(0, 15, 0), maxRows: 1).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ReportMessages.ReportTooManyRows, result.StatusMessage);
            Assert.Empty(_renderer.Requests);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        [Fact]
        public async Task ExportReportAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogsIt()
        {
            _repository.Throw = new InvalidOperationException("database down");

            var result = await Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(Export(), CancellationToken.None);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.Same(_repository.Throw, entry.Exception);
        }

        [Fact]
        public async Task ExportReportAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service(TestUsers.SignedIn(0, 15, 0)).ExportReportAsync(null!, CancellationToken.None));
        }
    }
}
