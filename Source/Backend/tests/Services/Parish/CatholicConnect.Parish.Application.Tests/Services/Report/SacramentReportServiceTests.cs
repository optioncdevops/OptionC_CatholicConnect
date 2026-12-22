namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="SacramentReportService"/>: the five reports (baptism, holy eucharist, confirmation, matrimony, bereavement and funeral) pass the page
    /// through; Print reads ReportLimits.PrintRowsMax rows from page one with the letterhead, the title and the range line, and refuses more rows with 422; Export
    /// reads ReportLimits.ExportRowsMax rows and answers an .xlsx with the letterhead, the headers, the row and the footer, and refuses more rows with 422; the
    /// parish gone; no user; the logged failures.
    /// </summary>
    public class SacramentReportServiceTests
    {
        private readonly FakeSacramentReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<SacramentReportService> _logger = new();

        /// <summary>The fifteen methods of the service.</summary>
        public static TheoryData<string> Methods { get; } =
        [
            "GetBaptismReport", "PrintBaptismReport", "ExportBaptismReport",
            "GetEucharistReport", "PrintEucharistReport", "ExportEucharistReport",
            "GetConfirmationReport", "PrintConfirmationReport", "ExportConfirmationReport",
            "GetMatrimonyReport", "PrintMatrimonyReport", "ExportMatrimonyReport",
            "GetFuneralReport", "PrintFuneralReport", "ExportFuneralReport"
        ];

        /// <summary>The five reports with the repository method, the title and the range label of each.</summary>
        public static TheoryData<string, string, string, string> Reports { get; } = new()
        {
            { "Baptism", nameof(ISacramentReportRepository.GetBaptismReportAsync), ReportTexts.BaptismReportTitle, "Baptism Date" },
            { "Eucharist", nameof(ISacramentReportRepository.GetEucharistReportAsync), ReportTexts.EucharistReportTitle, "Holy Eucharist Date" },
            { "Confirmation", nameof(ISacramentReportRepository.GetConfirmationReportAsync), ReportTexts.ConfirmationReportTitle, "Confirmation Date" },
            { "Matrimony", nameof(ISacramentReportRepository.GetMatrimonyReportAsync), ReportTexts.MatrimonyReportTitle, "Marriage Date" },
            { "Funeral", nameof(ISacramentReportRepository.GetFuneralReportAsync), ReportTexts.FuneralReportTitle, "Date Of Death" }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private SacramentReportService Service(UserContextData? user = null)
        {
            return new SacramentReportService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A range query of November 2026 asking for page 3 of 25 rows.</summary>
        /// <returns>The query.</returns>
        private static ReportRangeQueryDTO Range()
        {
            return new ReportRangeQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30), PageNumber = 3, PageSize = 25, Search = "Do" };
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name without "Async".</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(SacramentReportService service, string method)
        {
            return method switch
            {
                "GetBaptismReport" => service.GetBaptismReportAsync(Range()),
                "PrintBaptismReport" => service.PrintBaptismReportAsync(Range()),
                "ExportBaptismReport" => service.ExportBaptismReportAsync(Range()),
                "GetEucharistReport" => service.GetEucharistReportAsync(Range()),
                "PrintEucharistReport" => service.PrintEucharistReportAsync(Range()),
                "ExportEucharistReport" => service.ExportEucharistReportAsync(Range()),
                "GetConfirmationReport" => service.GetConfirmationReportAsync(Range()),
                "PrintConfirmationReport" => service.PrintConfirmationReportAsync(Range()),
                "ExportConfirmationReport" => service.ExportConfirmationReportAsync(Range()),
                "GetMatrimonyReport" => service.GetMatrimonyReportAsync(Range()),
                "PrintMatrimonyReport" => service.PrintMatrimonyReportAsync(Range()),
                "ExportMatrimonyReport" => service.ExportMatrimonyReportAsync(Range()),
                "GetFuneralReport" => service.GetFuneralReportAsync(Range()),
                "PrintFuneralReport" => service.PrintFuneralReportAsync(Range()),
                "ExportFuneralReport" => service.ExportFuneralReportAsync(Range()),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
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

        /// <summary>A Get passes the query unchanged to its repository method and answers the page.</summary>
        /// <param name="report">The report.</param>
        /// <param name="repositoryMethod">The repository method.</param>
        /// <param name="title">The title (not used here).</param>
        /// <param name="label">The range label (not used here).</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reports))]
        public async Task Get_PassesTheQueryAndAnswersThePage(string report, string repositoryMethod, string title, string label)
        {
            _ = title;
            _ = label;

            var result = await Call(Service(), "Get" + report + "Report");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(25, _repository.ReceivedPageSize);
            Assert.Equal(3, _repository.ReceivedPageNumber);
            Assert.Equal(new DateTime(2026, 11, 1), _repository.ReceivedQuery!.FromDate);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>The baptism Get answers the configured page itself.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBaptismReportAsync_AnswersThePage()
        {
            var result = await Service().GetBaptismReportAsync(Range());

            Assert.Same(_repository.Baptisms, result.ResultData);
        }

        /// <summary>A print reads page one of PrintRowsMax rows and answers the letterhead, the title, the range and search lines and the rows.</summary>
        /// <param name="report">The report.</param>
        /// <param name="repositoryMethod">The repository method.</param>
        /// <param name="title">The report title.</param>
        /// <param name="label">The range label.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reports))]
        public async Task Print_ReadsThePrintCapAndAnswersTheLetterhead(string report, string repositoryMethod, string title, string label)
        {
            var before = DateTime.UtcNow;

            var result = await Call(Service(), "Print" + report + "Report");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.ReceivedPageSize);
            Assert.Equal(1, _repository.ReceivedPageNumber);
            Assert.Equal(1, _reports.Calls);
            object data = result.ResultData!;
            var type = data.GetType();
            Assert.Same(_reports.Header, type.GetProperty(nameof(ReportPrintResult<>.Header))!.GetValue(data));
            Assert.Equal(title, type.GetProperty(nameof(ReportPrintResult<>.Title))!.GetValue(data));
            Assert.Equal([$"{label} From 01/11/2026 To 30/11/2026", "Search: Do"], (List<string>)type.GetProperty(nameof(ReportPrintResult<>.FilterLines))!.GetValue(data)!);
            Assert.Equal(1, type.GetProperty(nameof(ReportPrintResult<>.TotalCount))!.GetValue(data));
            Assert.InRange((DateTime)type.GetProperty(nameof(ReportPrintResult<>.PrintedOn))!.GetValue(data)!, before, DateTime.UtcNow);
        }

        /// <summary>The baptism print carries the rows of the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintBaptismReportAsync_CarriesTheRows()
        {
            var result = await Service().PrintBaptismReportAsync(Range());

            var print = Assert.IsType<ReportPrintResult<BaptismReportResult>>(result.ResultData);
            Assert.Same(_repository.Baptisms.Items, print.Rows);
            Assert.Equal(ReportTexts.BaptismReportTitle, print.Title);
        }

        /// <summary>The logo is attached to the letterhead of a print; a missing file is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Print_Logo_IsAttachedOrLogged()
        {
            _reports.Header!.LogoFileName = "logo.png";
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.png"] = [1, 2, 3];

            var result = await Service().PrintFuneralReportAsync(Range());

            var print = Assert.IsType<ReportPrintResult<FuneralReportResult>>(result.ResultData);
            Assert.Equal([1, 2, 3], print.Header.Logo);
            Assert.Empty(_logger.Entries);

            _reports.Header.LogoFileName = "gone.png";
            var missing = await Service().PrintFuneralReportAsync(Range());

            Assert.Equal(ErrorCodes.Success, missing.StatusCode);
            Assert.Equal([ParishLogMessages.LogoFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>More rows than one print holds are refused with 422 and the letterhead is not read.</summary>
        /// <param name="report">The report.</param>
        /// <param name="repositoryMethod">The repository method.</param>
        /// <param name="title">The title (not used here).</param>
        /// <param name="label">The range label (not used here).</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reports))]
        public async Task Print_TooManyRows_Returns422(string report, string repositoryMethod, string title, string label)
        {
            _ = title;
            _ = label;
            _repository.SetTotal(ReportLimits.PrintRowsMax + 1);

            var result = await Call(Service(), "Print" + report + "Report");

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>Exactly PrintRowsMax rows still print.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Print_AtTheCap_Prints()
        {
            _repository.SetTotal(ReportLimits.PrintRowsMax);

            var result = await Service().PrintMatrimonyReportAsync(Range());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        /// <summary>An export reads page one of ExportRowsMax rows and answers an .xlsx with the letterhead, the title, the range line and the footer.</summary>
        /// <param name="report">The report.</param>
        /// <param name="repositoryMethod">The repository method.</param>
        /// <param name="title">The report title.</param>
        /// <param name="label">The range label.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reports))]
        public async Task Export_ReadsTheExportCapAndAnswersAWorkbook(string report, string repositoryMethod, string title, string label)
        {
            var result = await Call(Service(), "Export" + report + "Report");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.ReceivedPageSize);
            Assert.Equal(1, _repository.ReceivedPageNumber);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            var texts = CellTexts(file.Content);
            Assert.Contains("Saint Mary", texts);
            Assert.Contains("1 Main Street, Springfield, 12345", texts);
            Assert.Contains(title, texts);
            Assert.Contains($"{label} From 01/11/2026 To 30/11/2026", texts);
            Assert.Contains("Search: Do", texts);
            Assert.Contains(texts, text => text.StartsWith("Printed On ", StringComparison.Ordinal) && text.EndsWith(" By Jane Doe", StringComparison.Ordinal));
        }

        /// <summary>The baptism export holds every header and the values of the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportBaptismReportAsync_HoldsTheHeadersAndTheRow()
        {
            var result = await Service().ExportBaptismReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            foreach (string header in new[] { "Baptism Code", "Name", "Family Name", "Baptism Name", "Father Name", "Mother Name", "Godfather Name", "Godmother Name", "Date Of Birth", "Baptism Date", "Place", "Minister", "Book Number", "Book Page", "Entry Number" })
            {
                Assert.Contains(header, texts);
            }

            foreach (string value in new[] { "B1", "Doe, John Paul", "Johannes", "Gus Godfather", "Fr Smith", "12" })
            {
                Assert.Contains(value, texts);
            }
        }

        /// <summary>The eucharist export holds every header and the values of the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportEucharistReportAsync_HoldsTheHeadersAndTheRow()
        {
            var result = await Service().ExportEucharistReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            foreach (string header in new[] { "Holy Eucharist Code", "Name", "Family Name", "Father Name", "Mother Name", "Holy Eucharist Date", "First Reconciliation Date", "Place", "Minister", "Book Number", "Book Page", "Entry Number" })
            {
                Assert.Contains(header, texts);
            }

            foreach (string value in new[] { "E1", "Roe, Ann", "Rob Roe", "Fr Jones" })
            {
                Assert.Contains(value, texts);
            }
        }

        /// <summary>The confirmation export holds every header and the values of the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportConfirmationReportAsync_HoldsTheHeadersAndTheRow()
        {
            var result = await Service().ExportConfirmationReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            foreach (string header in new[] { "Confirmation Code", "Name", "Family Name", "Confirmation Name", "Father Name", "Mother Name", "Sponsor Name", "Confirmation Date", "Place", "Minister", "Book Number", "Book Page", "Entry Number" })
            {
                Assert.Contains(header, texts);
            }

            foreach (string value in new[] { "C1", "Gamma, Cal", "Paulus", "Sam Sponsor", "Cathedral", "Bishop Brown" })
            {
                Assert.Contains(value, texts);
            }
        }

        /// <summary>The matrimony export holds every header and the values of the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportMatrimonyReportAsync_HoldsTheHeadersAndTheRow()
        {
            var result = await Service().ExportMatrimonyReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            foreach (string header in new[] { "Matrimony Code", "Bridegroom", "Bridegroom Father Name", "Bridegroom Mother Name", "Bride", "Bride Father Name", "Bride Mother Name", "Marriage Date", "First Witness", "Second Witness", "Place", "Minister", "Book Number", "Book Page", "Entry Number" })
            {
                Assert.Contains(header, texts);
            }

            foreach (string value in new[] { "X1", "Groom, Gus", "Bride, Bea Lee", "Wit One", "Wit Two", "9" })
            {
                Assert.Contains(value, texts);
            }
        }

        /// <summary>The funeral export holds every header and the values of the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportFuneralReportAsync_HoldsTheHeadersAndTheRow()
        {
            var result = await Service().ExportFuneralReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            foreach (string header in new[] { "Funeral Code", "Name", "Family Name", "Date Of Death", "Place Of Death", "Cause Of Death", "Spouse Name", "Burial Date", "Burial Place", "Funeral Place", "Minister", "Book Number", "Book Page", "Entry Number" })
            {
                Assert.Contains(header, texts);
            }

            foreach (string value in new[] { "D1", "Delta, Dan", "Home", "Dora Delta", "Town Cemetery" })
            {
                Assert.Contains(value, texts);
            }
        }

        /// <summary>The dates of an export are typed as Excel dates.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportBaptismReportAsync_WritesTheDatesAsDates()
        {
            var result = await Service().ExportBaptismReportAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains(new DateTime(2026, 11, 5).ToOADate().ToString(CultureInfo.InvariantCulture), texts);
            Assert.Contains(new DateTime(2000, 1, 2).ToOADate().ToString(CultureInfo.InvariantCulture), texts);
        }

        /// <summary>More rows than one export holds are refused with 422 and the letterhead is not read.</summary>
        /// <param name="report">The report.</param>
        /// <param name="repositoryMethod">The repository method.</param>
        /// <param name="title">The title (not used here).</param>
        /// <param name="label">The range label (not used here).</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reports))]
        public async Task Export_TooManyRows_Returns422(string report, string repositoryMethod, string title, string label)
        {
            _ = title;
            _ = label;
            _repository.SetTotal(ReportLimits.ExportRowsMax + 1);

            var result = await Call(Service(), "Export" + report + "Report");

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print or an export of a parish that is gone answers NotFound.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("PrintBaptismReport")]
        [InlineData("ExportEucharistReport")]
        [InlineData("PrintConfirmationReport")]
        [InlineData("ExportMatrimonyReport")]
        [InlineData("PrintFuneralReport")]
        public async Task PrintOrExport_ParishGone_ReturnsNotFound(string method)
        {
            _reports.Header = null;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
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
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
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
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.SacramentReportFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
