namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="CustomReportService"/>: the catalogue (an undefined type refused), the list and the report passed through, a missing report, the
    /// preview with the chosen columns, the run with the saved columns, the print and the export (the letterhead, the title, the type and description lines,
    /// the typed columns, the row caps), the save, update and delete outcomes, no user, the logged failures.
    /// </summary>
    public class CustomReportServiceTests
    {
        private readonly FakeCustomReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<CustomReportService> _logger = new();

        /// <summary>The ten methods of the service.</summary>
        public static TheoryData<string> Methods { get; } =
        [
            "GetColumns", "GetReports", "GetReport", "PreviewReport", "RunReport", "PrintReport", "ExportReport", "SaveReport", "UpdateReport", "DeleteReport"
        ];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private CustomReportService Service(UserContextData? user = null)
        {
            return new CustomReportService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name without "Async".</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(CustomReportService service, string method)
        {
            return method switch
            {
                "GetColumns" => service.GetColumnsAsync(CustomReportType.Member),
                "GetReports" => service.GetReportsAsync(new CustomReportListQueryDTO()),
                "GetReport" => service.GetReportAsync(5),
                "PreviewReport" => service.PreviewReportAsync(new CustomReportPreviewQueryDTO { ColumnIds = [12, 10] }),
                "RunReport" => service.RunReportAsync(new CustomReportRunQueryDTO { Id = 5 }),
                "PrintReport" => service.PrintReportAsync(5),
                "ExportReport" => service.ExportReportAsync(5),
                "SaveReport" => service.SaveReportAsync(new CustomReportDTO { Name = "Members", ColumnIds = [12] }),
                "UpdateReport" => service.UpdateReportAsync(new CustomReportUpdateDTO { Id = 5, Name = "Members", ColumnIds = [12] }),
                "DeleteReport" => service.DeleteReportAsync(5),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
        }

        /// <summary>The texts of every cell of the first worksheet of a workbook.</summary>
        /// <param name="file">The workbook.</param>
        /// <returns>The texts.</returns>
        private static List<string> CellTexts(byte[] file)
        {
            using var stream = new MemoryStream(file);
            using var document = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(stream, false);
            var part = document.WorkbookPart!.WorksheetParts.Single();
            return [.. part.Worksheet!.Descendants<DocumentFormat.OpenXml.Spreadsheet.Cell>().Select(cell => cell.InnerText)];
        }

        /// <summary>The catalogue of a type is answered; an undefined type is refused without a read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetColumnsAsync_AnswersTheCatalogueOrRefusesAnUnknownType()
        {
            var result = await Service().GetColumnsAsync(CustomReportType.Staff);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Columns, result.ResultData);
            Assert.Equal(CustomReportType.Staff, _repository.ReceivedType);

            var unknown = await Service().GetColumnsAsync((CustomReportType)4);
            Assert.Equal(ErrorCodes.BadRequest, unknown.StatusCode);
            Assert.Equal(ParishMessages.CustomReportTypeInvalid, unknown.StatusMessage);
            Assert.Single(_repository.Calls);
        }

        /// <summary>The list and one report are passed through; a missing report answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetReportsAndGetReport_PassThroughOrNotFound()
        {
            var list = await Service().GetReportsAsync(new CustomReportListQueryDTO { Search = "Mem" });
            Assert.Same(_repository.List, list.ResultData);

            var report = await Service().GetReportAsync(5);
            Assert.Equal(ErrorCodes.Success, report.StatusCode);
            Assert.Same(_repository.Report, report.ResultData);

            _repository.Report = null;
            var missing = await Service().GetReportAsync(6);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>The preview runs the chosen type, columns and page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewReportAsync_RunsTheChosenColumns()
        {
            var result = await Service().PreviewReportAsync(new CustomReportPreviewQueryDTO { ReportType = CustomReportType.Family, ColumnIds = [202, 208], PageNumber = 2, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Data, result.ResultData);
            Assert.Equal(CustomReportType.Family, _repository.ReceivedType);
            Assert.Equal([202, 208], _repository.ReceivedColumns);
            Assert.Equal((2, 25), (_repository.ReceivedPageNumber, _repository.ReceivedPageSize));
        }

        /// <summary>A preview whose columns are not all catalogue columns of the type (the procedure left some out) answers 422 with the columns message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewReportAsync_ColumnsNotOfTheType_ReturnsUnprocessableEntity()
        {
            var result = await Service().PreviewReportAsync(new CustomReportPreviewQueryDTO { ReportType = CustomReportType.Family, ColumnIds = [202, 208, 999] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.CustomReportColumnsInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An identifier below 1 is refused with 400 before any read, print, export or delete.</summary>
        /// <param name="method">The method.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("GetReport", 0)]
        [InlineData("GetReport", -1)]
        [InlineData("PrintReport", 0)]
        [InlineData("ExportReport", 0)]
        [InlineData("DeleteReport", -4)]
        public async Task IdentifierBelowOne_ReturnsBadRequestWithoutReading(string method, int id)
        {
            var service = Service();
            var result = method switch
            {
                "GetReport" => await service.GetReportAsync(id),
                "PrintReport" => await service.PrintReportAsync(id),
                "ExportReport" => await service.ExportReportAsync(id),
                _ => await service.DeleteReportAsync(id)
            };

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.CustomReportInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>The run reads the report and runs its saved type and columns; a missing report is not run.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RunReportAsync_RunsTheSavedColumnsOrNotFound()
        {
            var result = await Service().RunReportAsync(new CustomReportRunQueryDTO { Id = 5, PageNumber = 3, PageSize = 10 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(CustomReportType.Member, _repository.ReceivedType);
            Assert.Equal([12, 40], _repository.ReceivedColumns);
            Assert.Equal((3, 10), (_repository.ReceivedPageNumber, _repository.ReceivedPageSize));

            _repository.Report = null;
            var missing = await Service().RunReportAsync(new CustomReportRunQueryDTO { Id = 6 });
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(1, _repository.Calls.Count(call => call == nameof(ICustomReportRepository.RunAsync)));
        }

        /// <summary>The print carries the letterhead, the report name, the type and description lines, the columns and the rows of page one of PrintRowsMax.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintReportAsync_CarriesTheReport()
        {
            var result = await Service().PrintReportAsync(5);

            var print = Assert.IsType<CustomReportPrintResult>(result.ResultData);
            Assert.Same(_reports.Header, print.Header);
            Assert.Equal("Member Sacraments", print.Title);
            Assert.Equal(["Report Type: Member", "Baptisms of the members"], print.FilterLines);
            Assert.Same(_repository.Data.Columns, print.Columns);
            Assert.Same(_repository.Data.Rows, print.Rows);
            Assert.Equal((1, ReportLimits.PrintRowsMax), (_repository.ReceivedPageNumber, _repository.ReceivedPageSize));
        }

        /// <summary>The export writes the letterhead, the name, the lines, the labels, the typed values and the footer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportReportAsync_WritesTheWorkbook()
        {
            var result = await Service().ExportReportAsync(5);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            var texts = CellTexts(file.Content);
            foreach (string text in new[] { "Saint Mary", "Member Sacraments", "Report Type: Member", "Last Name", "Baptism Date", "Alpha" })
            {
                Assert.Contains(text, texts);
            }

            Assert.Contains(new DateTime(1990, 7, 1).ToOADate().ToString(CultureInfo.InvariantCulture), texts);
            Assert.Contains(texts, text => text.StartsWith("Printed On ", StringComparison.Ordinal));
            Assert.Equal((1, ReportLimits.ExportRowsMax), (_repository.ReceivedPageNumber, _repository.ReceivedPageSize));
        }

        /// <summary>A print or an export above its cap is refused with 422 without the letterhead; a missing report or parish answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_CapsAndNotFound()
        {
            _repository.Data.TotalCount = ReportLimits.PrintRowsMax + 1;
            var print = await Service().PrintReportAsync(5);
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.ReportTooManyRowsToPrint), (print.StatusCode, print.StatusMessage));

            _repository.Data.TotalCount = ReportLimits.ExportRowsMax + 1;
            var export = await Service().ExportReportAsync(5);
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.ReportTooManyRowsToExport), (export.StatusCode, export.StatusMessage));
            Assert.Equal(0, _reports.Calls);

            _repository.Data.TotalCount = 1;
            _reports.Header = null;
            Assert.Equal(ErrorCodes.NotFound, (await Service().PrintReportAsync(5)).StatusCode);

            _repository.Report = null;
            Assert.Equal(ErrorCodes.NotFound, (await Service().ExportReportAsync(5)).StatusCode);
        }

        /// <summary>The save answers 201 with the new id, or maps the refusals.</summary>
        /// <param name="outcome">The procedure's result.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(9, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(-99, ErrorCodes.Conflict, "A Report With This Name Already Exists.")]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, "A Selected Column Is Not Valid For The Report Type.")]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SaveReportAsync_MapsTheOutcome(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveReportAsync(new CustomReportDTO { Name = "Members", ColumnIds = [12] });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            object? expected = outcome > 0 ? outcome : null;
            Assert.Equal(expected, result.ResultData);
        }

        /// <summary>The update and the delete answer their success or map the refusals.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateAndDelete_MapTheOutcome()
        {
            _repository.Outcome = 1;
            var updated = await Service().UpdateReportAsync(new CustomReportUpdateDTO { Id = 5 });
            var deleted = await Service().DeleteReportAsync(5);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (updated.StatusCode, updated.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (deleted.StatusCode, deleted.StatusMessage));

            _repository.Outcome = 0;
            Assert.Equal(ErrorCodes.NotFound, (await Service().UpdateReportAsync(new CustomReportUpdateDTO { Id = 5 })).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteReportAsync(5)).StatusCode);

            _repository.Outcome = -99;
            Assert.Equal(ErrorCodes.Conflict, (await Service().UpdateReportAsync(new CustomReportUpdateDTO { Id = 5 })).StatusCode);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CustomReportService.MapRefusal(CustomReportSaveStatus.Done));
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task NoUser_ReturnsUnAuthorizedWithoutReading(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task RepositoryThrows_ReturnsInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([ParishLogMessages.CustomReportFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
