namespace CatholicConnect.Parish.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ParishReportService"/>: the family statistics (options, a church not of the parish refused, print and export with the year and church
    /// lines), the ministry members report (options, an unknown kind refused, print and export with the kind and ministry lines, a ministry not of the parish not
    /// found, the caps) and the parish ministries report (print and export, the caps); no user; the logged failures.
    /// </summary>
    public class ParishReportServiceTests
    {
        private readonly FakeParishReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<ParishReportService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ParishReportService Service(UserContextData? user = null)
        {
            return new ParishReportService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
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

        /// <summary>The filter lists are answered as read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyStatisticsOptionsAsync_AnswersTheLists()
        {
            var result = await Service().GetFamilyStatisticsOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        /// <summary>The statistics are answered as read; the query is passed on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetFamilyStatisticsAsync_AnswersTheStatistics()
        {
            var query = new FamilyStatisticsQueryDTO { Year = 2025, ChurchId = 12 };

            var result = await Service().GetFamilyStatisticsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Statistics, result.ResultData);
            Assert.Same(query, _repository.ReceivedStatisticsQuery);
        }

        /// <summary>A church that is not of the parish is refused with 422 by the read, the print and the export, without a letterhead.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FamilyStatistics_ChurchNotOfTheParish_Returns422()
        {
            _repository.Statistics = null;
            var query = new FamilyStatisticsQueryDTO { Year = 2025, ChurchId = 99 };

            var results = new[] { await Service().GetFamilyStatisticsAsync(query), await Service().PrintFamilyStatisticsAsync(query), await Service().ExportFamilyStatisticsAsync(query) };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ParishMessages.FamilyMissionParishInvalid, result.StatusMessage));
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>The print holds the months with the letterhead, the year and the church lines.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintFamilyStatisticsAsync_HoldsTheMonthsAndTheFilterLines()
        {
            var result = await Service().PrintFamilyStatisticsAsync(new FamilyStatisticsQueryDTO { Year = 2025, ChurchId = 12 });

            var print = Assert.IsType<ReportPrintResult<FamilyStatisticsMonthResult>>(result.ResultData);
            Assert.Equal("Family Statistics Report", print.Title);
            Assert.Equal(["Year: 2025", "Parish Or Mission Parish: Saint Mary"], print.FilterLines);
            Assert.Same(_repository.Statistics!.Months, print.Rows);
            Assert.Equal(2, print.TotalCount);
            Assert.Same(_reports.Header, print.Header);
        }

        /// <summary>The print of every family names the church "All".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintFamilyStatisticsAsync_EveryFamily_NamesAll()
        {
            _repository.Statistics!.ChurchName = null;

            var result = await Service().PrintFamilyStatisticsAsync(new FamilyStatisticsQueryDTO { Year = 2025 });

            Assert.Equal(["Year: 2025", "Parish Or Mission Parish: All"], Assert.IsType<ReportPrintResult<FamilyStatisticsMonthResult>>(result.ResultData).FilterLines);
        }

        /// <summary>The export writes the month names and the five counts under the headers.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportFamilyStatisticsAsync_WritesTheMonthsAndCounts()
        {
            var result = await Service().ExportFamilyStatisticsAsync(new FamilyStatisticsQueryDTO { Year = 2025 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            var texts = CellTexts(file.Content);
            Assert.Contains("Family Statistics Report", texts);
            Assert.Contains("Year: 2025", texts);
            Assert.Contains("Transferred Families", texts);
            Assert.Contains("January", texts);
            Assert.Contains("February", texts);
            Assert.Contains("40", texts);
            Assert.Contains("Printed On", string.Join(" ", texts), StringComparison.Ordinal);
        }

        /// <summary>A print or an export of a parish that is gone answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_ParishGone_ReturnNotFound()
        {
            _reports.Header = null;
            var service = Service();

            Assert.Equal(ErrorCodes.NotFound, (await service.PrintFamilyStatisticsAsync(new FamilyStatisticsQueryDTO { Year = 2025 })).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await service.ExportFamilyStatisticsAsync(new FamilyStatisticsQueryDTO { Year = 2025 })).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await service.PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await service.ExportMinistryMembersAsync(new MinistryMemberReportQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await service.PrintMinistriesAsync(new MinistryReportQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await service.ExportMinistriesAsync(new MinistryReportQueryDTO())).StatusCode);
        }

        /// <summary>The ministries of a known kind are answered; the kind is passed on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMinistryOptionsAsync_KnownKind_AnswersTheMinistries()
        {
            var result = await Service().GetMinistryOptionsAsync(MinistryKind.Community);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Ministries, result.ResultData);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
        }

        /// <summary>An unknown kind is refused with 400 without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMinistryOptionsAsync_UnknownKind_Returns400()
        {
            var result = await Service().GetMinistryOptionsAsync((MinistryKind)3);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.ReportMinistryKindInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The members page is answered as read with the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMinistryMembersAsync_AnswersThePage()
        {
            var result = await Service().GetMinistryMembersAsync(new MinistryMemberReportQueryDTO { PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Members, result.ResultData);
            Assert.Equal(25, _repository.ReceivedPageSize);
        }

        /// <summary>The print of one ministry reads the print cap and names the kind and the ministry; the search line follows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintMinistryMembersAsync_OneMinistry_NamesTheKindAndMinistry()
        {
            var result = await Service().PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO { Kind = MinistryKind.Association, MinistryId = 9, Search = "Do", PageNumber = 3, PageSize = 10 });

            var print = Assert.IsType<ReportPrintResult<MinistryMemberReportResult>>(result.ResultData);
            Assert.Equal("Ministry Members Report", print.Title);
            Assert.Equal(["Ministry Type: Association", "Ministry: Youth Group", "Search: Do"], print.FilterLines);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.ReceivedPageSize);
            Assert.Equal(1, _repository.ReceivedPageNumber);
            Assert.Equal(MinistryKind.Association, _repository.ReceivedKind);
        }

        /// <summary>The print of every ministry of the kind names the ministry "All" and reads no ministry list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintMinistryMembersAsync_EveryMinistry_NamesAll()
        {
            var result = await Service().PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO { Kind = MinistryKind.Council });

            Assert.Equal(["Ministry Type: Council", "Ministry: All"], Assert.IsType<ReportPrintResult<MinistryMemberReportResult>>(result.ResultData).FilterLines);
            Assert.DoesNotContain(nameof(IParishReportRepository.GetMinistryOptionsAsync), _repository.Calls);
        }

        /// <summary>A ministry that is not a live ministry of the kind in the parish is not found by the print and the export.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExportMinistryMembers_UnknownMinistry_ReturnNotFound()
        {
            var query = new MinistryMemberReportQueryDTO { MinistryId = 77 };

            var print = await Service().PrintMinistryMembersAsync(query);
            var export = await Service().ExportMinistryMembersAsync(query);

            Assert.Equal(ErrorCodes.NotFound, print.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, export.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, export.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>More rows than one print or export holds are refused with 422 without a letterhead.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MinistryMembers_TooManyRows_Return422()
        {
            _repository.Members.TotalCount = ReportLimits.ExportRowsMax + 1;

            var print = await Service().PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO { MinistryId = 9 });
            var export = await Service().ExportMinistryMembersAsync(new MinistryMemberReportQueryDTO { MinistryId = 9 });

            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, print.StatusMessage);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, export.StatusMessage);
            Assert.Equal(ErrorCodes.UnprocessableEntity, export.StatusCode);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>The export of the members writes the person, the role, the dates and the status word, at the export cap.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportMinistryMembersAsync_WritesTheColumns()
        {
            var result = await Service().ExportMinistryMembersAsync(new MinistryMemberReportQueryDTO { Kind = MinistryKind.Association, MinistryId = 9 });

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains("Ministry Members Report", texts);
            Assert.Contains("Ministry: Youth Group", texts);
            Assert.Contains("Date Of Exit", texts);
            Assert.Contains("Doe, Ann", texts);
            Assert.Contains("Director", texts);
            Assert.Contains("Exit", texts);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.ReceivedPageSize);
        }

        /// <summary>The ministries page is answered as read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMinistriesAsync_AnswersThePage()
        {
            var result = await Service().GetMinistriesAsync(new MinistryReportQueryDTO { Kind = MinistryKind.Council });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.MinistryPage, result.ResultData);
        }

        /// <summary>The print of the ministries names the kind, or "All" for every kind.</summary>
        /// <param name="kind">The kind, or null.</param>
        /// <param name="line">The expected kind line.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(null, "Ministry Type: All")]
        [InlineData(MinistryKind.Community, "Ministry Type: Community")]
        public async Task PrintMinistriesAsync_NamesTheKind(MinistryKind? kind, string line)
        {
            var result = await Service().PrintMinistriesAsync(new MinistryReportQueryDTO { Kind = kind });

            var print = Assert.IsType<ReportPrintResult<MinistryReportResult>>(result.ResultData);
            Assert.Equal("Parish Ministries Report", print.Title);
            Assert.Equal([line], print.FilterLines);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.ReceivedPageSize);
        }

        /// <summary>The export of the ministries writes the kind word, the heads, the status and the count.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportMinistriesAsync_WritesTheColumns()
        {
            var result = await Service().ExportMinistriesAsync(new MinistryReportQueryDTO());

            var texts = CellTexts(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Contains("Ministry Head", texts);
            Assert.Contains("Council", texts);
            Assert.Contains("Finance Council", texts);
            Assert.Contains("Doe, Ann", texts);
            Assert.Contains("Inactive", texts);
            Assert.Contains("6", texts);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.ReceivedPageSize);
        }

        /// <summary>More ministries than one print or export holds are refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Ministries_TooManyRows_Return422()
        {
            _repository.MinistryPage.TotalCount = ReportLimits.ExportRowsMax + 1;

            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, (await Service().PrintMinistriesAsync(new MinistryReportQueryDTO())).StatusMessage);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, (await Service().ExportMinistriesAsync(new MinistryReportQueryDTO())).StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());
            var statistics = new FamilyStatisticsQueryDTO { Year = 2025 };

            ResultArgs[] results =
            [
                await service.GetFamilyStatisticsOptionsAsync(), await service.GetFamilyStatisticsAsync(statistics), await service.PrintFamilyStatisticsAsync(statistics),
                await service.ExportFamilyStatisticsAsync(statistics), await service.GetMinistryOptionsAsync(MinistryKind.Council),
                await service.GetMinistryMembersAsync(new MinistryMemberReportQueryDTO()), await service.PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO()),
                await service.ExportMinistryMembersAsync(new MinistryMemberReportQueryDTO()), await service.GetMinistriesAsync(new MinistryReportQueryDTO()),
                await service.PrintMinistriesAsync(new MinistryReportQueryDTO()), await service.ExportMinistriesAsync(new MinistryReportQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with the template of its report.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();
            var statistics = new FamilyStatisticsQueryDTO { Year = 2025 };

            ResultArgs[] results =
            [
                await service.GetFamilyStatisticsOptionsAsync(), await service.GetFamilyStatisticsAsync(statistics), await service.PrintFamilyStatisticsAsync(statistics),
                await service.ExportFamilyStatisticsAsync(statistics), await service.GetMinistryOptionsAsync(MinistryKind.Council),
                await service.GetMinistryMembersAsync(new MinistryMemberReportQueryDTO()), await service.PrintMinistryMembersAsync(new MinistryMemberReportQueryDTO()),
                await service.ExportMinistryMembersAsync(new MinistryMemberReportQueryDTO()), await service.GetMinistriesAsync(new MinistryReportQueryDTO()),
                await service.PrintMinistriesAsync(new MinistryReportQueryDTO()), await service.ExportMinistriesAsync(new MinistryReportQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Equal(
            [
                ParishLogMessages.FamilyStatisticsOptionsFailed, ParishLogMessages.FamilyStatisticsFailed, ParishLogMessages.FamilyStatisticsFailed, ParishLogMessages.FamilyStatisticsFailed,
                ParishLogMessages.MinistryReportFailed, ParishLogMessages.MinistryReportFailed, ParishLogMessages.MinistryReportFailed, ParishLogMessages.MinistryReportFailed,
                ParishLogMessages.MinistryReportFailed, ParishLogMessages.MinistryReportFailed, ParishLogMessages.MinistryReportFailed
            ], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }
    }
}
