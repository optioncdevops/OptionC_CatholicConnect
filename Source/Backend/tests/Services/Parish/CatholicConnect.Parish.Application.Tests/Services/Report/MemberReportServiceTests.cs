namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="MemberReportService"/>: the pages passed through; Print reads ReportLimits.PrintRowsMax rows from page one with the letterhead, the
    /// logo, the title and the filter lines, and refuses more rows with 422; Export reads ReportLimits.ExportRowsMax rows and answers an .xlsx with the
    /// letterhead, the headers, the typed rows and the footer, and refuses more rows with 422; the parish gone; no user; the logged failures.
    /// </summary>
    public class MemberReportServiceTests
    {
        private readonly FakeMemberReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<MemberReportService> _logger = new();

        /// <summary>The twelve methods of the service.</summary>
        public static TheoryData<string> Methods { get; } =
        [
            "GetBirthdays", "PrintBirthdays", "ExportBirthdays",
            "GetRegisteredMembers", "PrintRegisteredMembers", "ExportRegisteredMembers",
            "GetParishMembers", "PrintParishMembers", "ExportParishMembers",
            "GetMemberNotes", "PrintMemberNotes", "ExportMemberNotes"
        ];

        /// <summary>The four print methods with the repository method each calls.</summary>
        public static TheoryData<string, string> PrintMethods { get; } = new()
        {
            { "PrintBirthdays", nameof(IMemberReportRepository.GetBirthdaysAsync) },
            { "PrintRegisteredMembers", nameof(IMemberReportRepository.GetRegisteredMembersAsync) },
            { "PrintParishMembers", nameof(IMemberReportRepository.GetParishMembersAsync) },
            { "PrintMemberNotes", nameof(IMemberReportRepository.GetMemberNotesAsync) }
        };

        /// <summary>The four export methods with the repository method each calls.</summary>
        public static TheoryData<string, string> ExportMethods { get; } = new()
        {
            { "ExportBirthdays", nameof(IMemberReportRepository.GetBirthdaysAsync) },
            { "ExportRegisteredMembers", nameof(IMemberReportRepository.GetRegisteredMembersAsync) },
            { "ExportParishMembers", nameof(IMemberReportRepository.GetParishMembersAsync) },
            { "ExportMemberNotes", nameof(IMemberReportRepository.GetMemberNotesAsync) }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MemberReportService Service(UserContextData? user = null)
        {
            return new MemberReportService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A range query of November 2026 asking for page 3 of 25 rows.</summary>
        /// <returns>The query.</returns>
        private static ReportRangeQueryDTO Range()
        {
            return new ReportRangeQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30), PageNumber = 3, PageSize = 25, Search = "Do" };
        }

        /// <summary>A parish member query with every filter.</summary>
        /// <returns>The query.</returns>
        private static ParishMemberReportQueryDTO Parish()
        {
            return new ParishMemberReportQueryDTO { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 12, 31), BirthFromDate = new DateTime(1980, 1, 1), BirthToDate = new DateTime(1990, 12, 31), Gender = 1, PageNumber = 2, PageSize = 25 };
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name without "Async".</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(MemberReportService service, string method)
        {
            return method switch
            {
                "GetBirthdays" => service.GetBirthdaysAsync(Range()),
                "PrintBirthdays" => service.PrintBirthdaysAsync(Range()),
                "ExportBirthdays" => service.ExportBirthdaysAsync(Range()),
                "GetRegisteredMembers" => service.GetRegisteredMembersAsync(Range()),
                "PrintRegisteredMembers" => service.PrintRegisteredMembersAsync(Range()),
                "ExportRegisteredMembers" => service.ExportRegisteredMembersAsync(Range()),
                "GetParishMembers" => service.GetParishMembersAsync(Parish()),
                "PrintParishMembers" => service.PrintParishMembersAsync(Parish()),
                "ExportParishMembers" => service.ExportParishMembersAsync(Parish()),
                "GetMemberNotes" => service.GetMemberNotesAsync(Range()),
                "PrintMemberNotes" => service.PrintMemberNotesAsync(Range()),
                "ExportMemberNotes" => service.ExportMemberNotesAsync(Range()),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
        }

        /// <summary>Sets the total count of every page the fake answers.</summary>
        /// <param name="total">The total count.</param>
        private void SetTotal(int total)
        {
            _repository.Birthdays.TotalCount = total;
            _repository.Members.TotalCount = total;
            _repository.Notes.TotalCount = total;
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

        /// <summary>A Get passes the query unchanged and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBirthdaysAsync_PassesTheQueryAndAnswersThePage()
        {
            var query = Range();

            var result = await Service().GetBirthdaysAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Birthdays, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
            Assert.Equal(25, _repository.ReceivedPageSize);
            Assert.Equal(3, _repository.ReceivedPageNumber);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>Each Get calls its own repository method.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMethods_CallTheirRepositoryMethod()
        {
            var service = Service();

            await service.GetRegisteredMembersAsync(Range());
            await service.GetParishMembersAsync(Parish());
            await service.GetMemberNotesAsync(Range());

            Assert.Equal([nameof(IMemberReportRepository.GetRegisteredMembersAsync), nameof(IMemberReportRepository.GetParishMembersAsync), nameof(IMemberReportRepository.GetMemberNotesAsync)], _repository.Calls);
        }

        /// <summary>A print reads page one of PrintRowsMax rows and answers the rows with the letterhead.</summary>
        /// <param name="method">The print method.</param>
        /// <param name="repositoryMethod">The repository method it calls.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(PrintMethods))]
        public async Task Print_ReadsThePrintCapAndAnswersTheLetterhead(string method, string repositoryMethod)
        {
            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.ReceivedPageSize);
            Assert.Equal(1, _repository.ReceivedPageNumber);
            Assert.Equal(1, _reports.Calls);
            var header = (ReportHeaderResult)result.ResultData!.GetType().GetProperty(nameof(ReportPrintResult<>.Header))!.GetValue(result.ResultData)!;
            Assert.Same(_reports.Header, header);
        }

        /// <summary>The birthday print carries the title, the filter lines, the rows and the time.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintBirthdaysAsync_CarriesTheTitleFiltersAndRows()
        {
            var before = DateTime.UtcNow;

            var result = await Service().PrintBirthdaysAsync(Range());

            var print = Assert.IsType<ReportPrintResult<MemberReportRowResult>>(result.ResultData);
            Assert.Equal(ReportTexts.BirthdayTitle, print.Title);
            Assert.Equal(["Birthday From 01/11/2026 To 30/11/2026", "Search: Do"], print.FilterLines);
            Assert.Same(_repository.Birthdays.Items, print.Rows);
            Assert.Equal(1, print.TotalCount);
            Assert.InRange(print.PrintedOn, before, DateTime.UtcNow);
        }

        /// <summary>The parish member print names every filter, All for one not applied.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintParishMembersAsync_NamesEveryFilter()
        {
            var result = await Service().PrintParishMembersAsync(Parish());

            var print = Assert.IsType<ReportPrintResult<MemberListReportResult>>(result.ResultData);
            Assert.Equal(["Registered Date From 01/01/2026 To 31/12/2026", "Date Of Birth From 01/01/1980 To 31/12/1990", "Gender: Female", "Marital Status: All"], print.FilterLines);
        }

        /// <summary>The logo is attached to the letterhead of a print; a missing file is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Print_Logo_IsAttachedOrLogged()
        {
            _reports.Header!.LogoFileName = "logo.png";
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.png"] = [1, 2, 3];

            var result = await Service().PrintMemberNotesAsync(Range());

            var print = Assert.IsType<ReportPrintResult<MemberNoteReportResult>>(result.ResultData);
            Assert.Equal([1, 2, 3], print.Header.Logo);
            Assert.Empty(_logger.Entries);

            _reports.Header.LogoFileName = "gone.png";
            var missing = await Service().PrintMemberNotesAsync(Range());

            Assert.Equal(ErrorCodes.Success, missing.StatusCode);
            Assert.Equal([ParishLogMessages.LogoFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>More rows than one print holds are refused with 422 and the letterhead is not read.</summary>
        /// <param name="method">The print method.</param>
        /// <param name="repositoryMethod">The repository method it calls.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(PrintMethods))]
        public async Task Print_TooManyRows_Returns422(string method, string repositoryMethod)
        {
            SetTotal(ReportLimits.PrintRowsMax + 1);

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, result.StatusMessage);
            Assert.Equal("Too Many Rows To Print. Narrow The Filters Or Export To Excel.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>Exactly PrintRowsMax rows still print.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Print_AtTheCap_Prints()
        {
            SetTotal(ReportLimits.PrintRowsMax);

            var result = await Service().PrintRegisteredMembersAsync(Range());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        /// <summary>An export reads page one of ExportRowsMax rows and answers an .xlsx.</summary>
        /// <param name="method">The export method.</param>
        /// <param name="repositoryMethod">The repository method it calls.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ExportMethods))]
        public async Task Export_ReadsTheExportCapAndAnswersAWorkbook(string method, string repositoryMethod)
        {
            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.ReceivedPageSize);
            Assert.Equal(1, _repository.ReceivedPageNumber);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            var texts = CellTexts(file.Content);
            Assert.Contains("Saint Mary", texts);
            Assert.Contains("1 Main Street, Springfield, 12345", texts);
            Assert.Contains(texts, text => text.StartsWith("Printed On ", StringComparison.Ordinal) && text.EndsWith(" By Jane Doe", StringComparison.Ordinal));
        }

        /// <summary>The birthday export holds the title, the filters, the headers and the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportBirthdaysAsync_HoldsTheTitleHeadersAndRow()
        {
            var result = await Service().ExportBirthdaysAsync(Range());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains(ReportTexts.BirthdayTitle, texts);
            Assert.Contains("Birthday From 01/11/2026 To 30/11/2026", texts);
            Assert.Contains("Search: Do", texts);
            foreach (string header in new[] { "Code", "Member Name", "Family Name", "Date Of Birth", "Mobile Number", "Email" })
            {
                Assert.Contains(header, texts);
            }

            Assert.Contains("M1", texts);
            Assert.Contains("Doe, John", texts);
            Assert.Contains(new DateTime(1990, 3, 4).ToOADate().ToString(CultureInfo.InvariantCulture), texts);
        }

        /// <summary>The parish member export writes the coded values as words.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportParishMembersAsync_WritesTheCodedValuesAsWords()
        {
            var result = await Service().ExportParishMembersAsync(Parish());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains("Female", texts);
            Assert.Contains("Married", texts);
            Assert.Contains("Active", texts);
            Assert.Contains("Gender: Female", texts);
        }

        /// <summary>More rows than one export holds are refused with 422 and the letterhead is not read.</summary>
        /// <param name="method">The export method.</param>
        /// <param name="repositoryMethod">The repository method it calls.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ExportMethods))]
        public async Task Export_TooManyRows_Returns422(string method, string repositoryMethod)
        {
            SetTotal(ReportLimits.ExportRowsMax + 1);

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Equal("Too Many Rows To Export. Narrow The Filters.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([repositoryMethod], _repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print or an export of a parish that is gone answers NotFound.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("PrintBirthdays")]
        [InlineData("ExportBirthdays")]
        [InlineData("PrintParishMembers")]
        [InlineData("ExportMemberNotes")]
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
            Assert.Equal([ParishLogMessages.MemberReportFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
