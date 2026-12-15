namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="DirectoryReportService"/>: the page passed through; Print with the title of the type and the 422 above the print cap; Export with the
    /// columns of the type and the 422 above the export cap; the family drill-down found and not found; no user; the logged failures.
    /// </summary>
    public class DirectoryReportServiceTests
    {
        private readonly FakeDirectoryReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<DirectoryReportService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private DirectoryReportService Service(UserContextData? user = null)
        {
            return new DirectoryReportService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The texts of every cell of the first worksheet of a workbook.</summary>
        /// <param name="file">The workbook.</param>
        /// <returns>The texts, row by row.</returns>
        private static List<string> CellTexts(byte[] file)
        {
            using var stream = new MemoryStream(file);
            using var document = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(stream, false);
            var part = document.WorkbookPart!.WorksheetParts.Single();
            return [.. part.Worksheet!.Descendants<DocumentFormat.OpenXml.Spreadsheet.Cell>().Select(cell => cell.InnerText)];
        }

        /// <summary>GetDirectoryAsync passes the query and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDirectoryAsync_AnswersThePage()
        {
            var result = await Service().GetDirectoryAsync(new DirectoryQueryDTO { Type = DirectoryType.Families, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal(25, _repository.ReceivedPageSize);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print is titled with the type and reads the print cap.</summary>
        /// <param name="type">The type.</param>
        /// <param name="title">The expected title.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(DirectoryType.ActiveMembers, "Active Members")]
        [InlineData(DirectoryType.InactiveMembers, "Inactive Members")]
        [InlineData(DirectoryType.ReligiousMen, "Religious Orders Men")]
        [InlineData(DirectoryType.ReligiousWomen, "Religious Orders Women")]
        [InlineData(DirectoryType.Clergy, "Clergy")]
        [InlineData(DirectoryType.Families, "Families")]
        public async Task PrintDirectoryAsync_IsTitledWithTheType(DirectoryType type, string title)
        {
            var result = await Service().PrintDirectoryAsync(new DirectoryQueryDTO { Type = type, Search = "Do" });

            var print = Assert.IsType<ReportPrintResult<DirectoryEntryResult>>(result.ResultData);
            Assert.Equal(title, print.Title);
            Assert.Equal(["Search: Do"], print.FilterLines);
            Assert.Same(_reports.Header, print.Header);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.ReceivedPageSize);
        }

        /// <summary>More rows than one print holds are refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintDirectoryAsync_TooManyRows_Returns422()
        {
            _repository.Page.TotalCount = ReportLimits.PrintRowsMax + 1;

            var result = await Service().PrintDirectoryAsync(new DirectoryQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>The export writes the columns of the type.</summary>
        /// <param name="type">The type.</param>
        /// <param name="expected">A header the type has.</param>
        /// <param name="absent">A header the type does not have.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(DirectoryType.ActiveMembers, "Marital Status", "Total Members")]
        [InlineData(DirectoryType.InactiveMembers, "Gender", "Position")]
        [InlineData(DirectoryType.ReligiousMen, "Position", "Family Name")]
        [InlineData(DirectoryType.ReligiousWomen, "Date Of Birth", "Gender")]
        [InlineData(DirectoryType.Clergy, "Position", "Date Of Birth")]
        [InlineData(DirectoryType.Families, "Total Members", "Gender")]
        public async Task ExportDirectoryAsync_WritesTheColumnsOfTheType(DirectoryType type, string expected, string absent)
        {
            var result = await Service().ExportDirectoryAsync(new DirectoryQueryDTO { Type = type });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            var texts = CellTexts(file.Content);
            Assert.Contains(expected, texts);
            Assert.DoesNotContain(absent, texts);
            Assert.Contains(ReportTexts.DirectoryTitle(type), texts);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.ReceivedPageSize);
        }

        /// <summary>The family export writes the head and the member count.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportDirectoryAsync_Families_WritesTheHeadAndCount()
        {
            var result = await Service().ExportDirectoryAsync(new DirectoryQueryDTO { Type = DirectoryType.Families });

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains("Doe, John", texts);
            Assert.Contains("3", texts);
            Assert.Contains("Active", texts);
        }

        /// <summary>More rows than one export holds are refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportDirectoryAsync_TooManyRows_Returns422()
        {
            _repository.Page.TotalCount = ReportLimits.ExportRowsMax + 1;

            var result = await Service().ExportDirectoryAsync(new DirectoryQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print or an export of a parish that is gone answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_ParishGone_ReturnNotFound()
        {
            _reports.Header = null;

            Assert.Equal(ErrorCodes.NotFound, (await Service().PrintDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().ExportDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
        }

        /// <summary>GetFamilyAsync answers the family of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyAsync_Found_AnswersTheFamily()
        {
            var result = await Service().GetFamilyAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Family, result.ResultData);
            Assert.Equal(4, _repository.ReceivedFamilyId);
        }

        /// <summary>A family that is not of the parish answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyAsync_NotOfTheParish_ReturnsNotFound()
        {
            _repository.Family = null;

            var result = await Service().GetFamilyAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            Assert.Equal(ErrorCodes.UnAuthorized, (await service.GetDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await service.PrintDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await service.ExportDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await service.GetFamilyAsync(4)).StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            Assert.Equal(ErrorCodes.InternalServerError, (await service.GetDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await service.PrintDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await service.ExportDirectoryAsync(new DirectoryQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await service.GetFamilyAsync(4)).StatusCode);
            Assert.Equal([ParishLogMessages.DirectoryReportFailed, ParishLogMessages.DirectoryReportFailed, ParishLogMessages.DirectoryReportFailed, ParishLogMessages.DirectoryFamilyFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
