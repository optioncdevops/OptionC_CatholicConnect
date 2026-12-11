namespace CatholicConnect.JobPortal.Application.Tests.Services.Report
{
    /// <summary>
    /// Hand-written fake of IReportRepository: answers the configured reads, records whether a read was an export and whether the unit name was read.
    /// </summary>
    public sealed class FakeReportRepository: IReportRepository
    {
        /// <summary>Gets or sets the answer of GetJobReportAsync.</summary>
        public ReportReadResult<List<JobReportRowResult>> Jobs { get; set; } = new() { Result = (int)ReportStatus.Done, Data = [], TotalCount = 0 };

        /// <summary>Gets or sets the answer of GetApplicantReportAsync.</summary>
        public ReportReadResult<List<ApplicantReportExportRowResult>> Applicants { get; set; } = new() { Result = (int)ReportStatus.Done, Data = [], TotalCount = 0 };

        /// <summary>Gets or sets the answer of GetInterviewReportAsync.</summary>
        public ReportReadResult<List<InterviewReportRowResult>> Interviews { get; set; } = new() { Result = (int)ReportStatus.Done, Data = [], TotalCount = 0 };

        /// <summary>Gets or sets the answer of GetUnitNameAsync.</summary>
        public string? UnitName { get; set; } = "Diocese Of Test";

        /// <summary>Gets or sets a value indicating whether every read throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the isExport flags received, in order.</summary>
        public List<bool> ExportFlags { get; } = [];

        /// <summary>Gets the times the unit name was read.</summary>
        public int UnitNameReads { get; private set; }

        /// <summary>Answers the Job Report read.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">The export flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ReportReadResult<List<JobReportRowResult>>> GetJobReportAsync(JobReportQueryDTO query, bool isExport)
        {
            ExportFlags.Add(isExport);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(Jobs);
        }

        /// <summary>Answers the Applicant Report read.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">The export flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ReportReadResult<List<ApplicantReportExportRowResult>>> GetApplicantReportAsync(ApplicantReportQueryDTO query, bool isExport)
        {
            ExportFlags.Add(isExport);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(Applicants);
        }

        /// <summary>Answers the Interview Report read.</summary>
        /// <param name="query">The query.</param>
        /// <param name="isExport">The export flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ReportReadResult<List<InterviewReportRowResult>>> GetInterviewReportAsync(InterviewReportQueryDTO query, bool isExport)
        {
            ExportFlags.Add(isExport);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(Interviews);
        }

        /// <summary>Answers the unit name.</summary>
        /// <returns>The configured name.</returns>
        public Task<string?> GetUnitNameAsync()
        {
            UnitNameReads++;
            return Task.FromResult(UnitName);
        }
    }

    /// <summary>
    /// Tests for <see cref="ReportService"/> (PHASE.md B3 to B6, D9-10 to D9-14, U9-05; JP9 review R2): for each of the six methods a success test, the mapping of
    /// every refusal (-1 404, -2 403, -3 422, -4 422 on an export before any workbook is built, 500 on a page) and an exception test (500 with one Error log
    /// without personal data); the workbook: title lines, UTC headers, a minor row "An applicant" with Under 18 Yes and no e-mail, a withdrawn row without
    /// e-mail, a value starting with "=" written as text, the file names, a name search written as "Search By Name: Yes" (review fix S1); the export log line
    /// with the account id, the report kind and the row count only.
    /// </summary>
    public class ReportServiceTests
    {
        private static readonly JsonSerializerOptions _webJson = new(JsonSerializerDefaults.Web);
        private static readonly DateTime _at = new(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc);
        private readonly FakeReportRepository _repository = new();
        private readonly RecordingLogger<ReportService> _logger = new();

        /// <summary>The refusals of a page: the procedure code, the HTTP status and the catalog message.</summary>
        public static TheoryData<int, int, string> PageRefusals => new()
        {
            { (int)ReportStatus.JobNotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound },
            { (int)ReportStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly },
            { (int)ReportStatus.Invalid, ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid },
            { (int)ReportStatus.TooManyRows, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError },
            { 99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError }
        };

        /// <summary>The refusals of an export: the procedure code, the HTTP status and the catalog message.</summary>
        public static TheoryData<int, int, string> ExportRefusals => new()
        {
            { (int)ReportStatus.TooManyRows, ErrorCodes.UnprocessableEntity, ReportMessages.ReportTooManyRows },
            { (int)ReportStatus.Invalid, ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid },
            { (int)ReportStatus.JobNotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound },
            { (int)ReportStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly },
            { 99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError }
        };

        /// <summary>Builds the service under test for account 7, Ann Poster.</summary>
        /// <returns>The service.</returns>
        private ReportService Service()
        {
            return new ReportService(_repository, new UserContextData { UserId = 7, UserDetails = [new UserDetails { UserId = 7, FirstName = "Ann", LastName = "Poster" }] }, _logger);
        }

        /// <summary>Reads the worksheet XML of a workbook.</summary>
        /// <param name="file">The file the service answered.</param>
        /// <returns>The XML text of the first worksheet.</returns>
        private static string SheetXml(FileDownloadResult file)
        {
            using var zip = new ZipArchive(new MemoryStream(file.Content), ZipArchiveMode.Read);
            using var reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
            return reader.ReadToEnd();
        }

        /// <summary>Asserts a refused answer: its status, its message, no data, and no Information log (no export recorded).</summary>
        /// <param name="result">The answer.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        private void AssertRefused(ResultArgs result, int status, string message)
        {
            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Level == LogLevel.Information);
        }

        /// <summary>Asserts the exception path: 500 with the shared text, no data and one Error log naming the report kind and the account only.</summary>
        /// <param name="result">The answer.</param>
        /// <param name="kind">The report kind of the log line.</param>
        private void AssertFailed(ResultArgs result, ReportKind kind)
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            var log = Assert.Single(_logger.Entries);
            Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (log.Level, log.Exception?.GetType()));
            Assert.Equal($"Report {(int)kind} of account 7 failed.", log.Message);
        }

        [Fact]
        public async Task GetJobReportAsync_Done_ReturnsThePageWithTheTotal()
        {
            _repository.Jobs = new() { Result = (int)ReportStatus.Done, Data = [new() { JobId = 1, Title = "Organist" }], TotalCount = 21 };

            var result = await Service().GetJobReportAsync(new JobReportQueryDTO { PageNumber = 2, PageSize = 20 });
            var page = Assert.IsType<PagedResult<JobReportRowResult>>(result.ResultData);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal((21, 2, 20), (page.TotalCount, page.PageNumber, page.PageSize));
            Assert.Single(page.Items);
            Assert.Equal([false], _repository.ExportFlags);
        }

        [Theory]
        [MemberData(nameof(PageRefusals))]
        public async Task GetJobReportAsync_Refused_ReturnsTheMappedAnswer(int code, int status, string message)
        {
            _repository.Jobs = new() { Result = code };

            AssertRefused(await Service().GetJobReportAsync(new JobReportQueryDTO()), status, message);
        }

        [Fact]
        public async Task GetJobReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().GetJobReportAsync(new JobReportQueryDTO()), ReportKind.Job);
        }

        [Fact]
        public async Task ExportJobReportAsync_Done_ReturnsTheWorkbookWithTheTitleSearchAndLogsTheCount()
        {
            _repository.Jobs = new() { Result = (int)ReportStatus.Done, TotalCount = 1, Data = [new() { JobId = 1, Title = "Organist", HiringName = "Parish", State = 3, PublishAt = _at, ClosingDate = _at, Openings = 2, Total = 4 }] };

            var result = await Service().ExportJobReportAsync(new JobReportQueryDTO { Search = "  organ  " });
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            string xml = SheetXml(file);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal((ReportTexts.JobReportFileName, ExcelWorkbookHelper.ContentType), (file.FileName, file.ContentType));
            Assert.Contains("Diocese Of Test", xml, StringComparison.Ordinal);
            Assert.Contains(ReportTexts.JobReportTitle, xml, StringComparison.Ordinal);
            Assert.Contains("Filters: Search organ", xml, StringComparison.Ordinal);
            Assert.Contains("Open", xml, StringComparison.Ordinal);
            Assert.Equal([true], _repository.ExportFlags);
            Assert.Equal(["Account 7 exported report 1 with 1 rows."], _logger.Entries.Select(entry => entry.Message));
        }

        [Theory]
        [MemberData(nameof(ExportRefusals))]
        public async Task ExportJobReportAsync_Refused_AnswersBeforeAnyWorkbookIsBuilt(int code, int status, string message)
        {
            _repository.Jobs = new() { Result = code, TotalCount = 10_001 };

            AssertRefused(await Service().ExportJobReportAsync(new JobReportQueryDTO()), status, message);
            Assert.Equal(0, _repository.UnitNameReads);
        }

        [Fact]
        public async Task ExportJobReportAsync_NoLongerAPoster_ReturnsForbidden()
        {
            _repository.UnitName = null;

            AssertRefused(await Service().ExportJobReportAsync(new JobReportQueryDTO()), ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
        }

        [Fact]
        public async Task ExportJobReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().ExportJobReportAsync(new JobReportQueryDTO()), ReportKind.Job);
        }

        [Fact]
        public async Task GetApplicantReportAsync_Done_ReturnsThePageWithoutTheEmail()
        {
            _repository.Applicants = new() { Result = (int)ReportStatus.Done, Data = [new() { ApplicationId = 1, Email = "x@example.invalid" }], TotalCount = 31 };

            var result = await Service().GetApplicantReportAsync(new ApplicantReportQueryDTO { PageNumber = 2, PageSize = 30 });
            var page = Assert.IsType<PagedResult<ApplicantReportRowResult>>(result.ResultData);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal((31, 2), (page.TotalCount, page.PageNumber));
            Assert.Single(page.Items);
            Assert.DoesNotContain("email", JsonSerializer.Serialize(page, _webJson), StringComparison.OrdinalIgnoreCase);
            Assert.Equal([false], _repository.ExportFlags);
        }

        [Theory]
        [MemberData(nameof(PageRefusals))]
        public async Task GetApplicantReportAsync_Refused_ReturnsTheMappedAnswer(int code, int status, string message)
        {
            _repository.Applicants = new() { Result = code };

            AssertRefused(await Service().GetApplicantReportAsync(new ApplicantReportQueryDTO()), status, message);
        }

        [Fact]
        public async Task GetApplicantReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().GetApplicantReportAsync(new ApplicantReportQueryDTO()), ReportKind.Applicant);
        }

        [Fact]
        public async Task ExportApplicantReportAsync_Done_WritesTheMinorAndWithdrawnRulesAndLogsCountsOnly()
        {
            _repository.Applicants = new()
            {
                Result = (int)ReportStatus.Done,
                TotalCount = 3,
                Data =
                [
                    new() { ApplicationId = 1, JobTitle = "=SUM(A1:A9)", HiringName = "Parish", ApplicantName = "Ada Adult", IsUnderAge = false, Status = 1, AppliedAt = _at, StatusChangedAt = _at, Email = "ada@example.invalid" },
                    new() { ApplicationId = 2, JobTitle = "Organist", HiringName = "Parish", ApplicantName = null, IsUnderAge = true, Status = 1, AppliedAt = _at, StatusChangedAt = _at, Email = "kid@example.invalid" },
                    new() { ApplicationId = 3, JobTitle = "Organist", HiringName = "Parish", ApplicantName = "Wes Withdrawn", IsUnderAge = false, Status = 5, AppliedAt = _at, StatusChangedAt = _at, Email = "wes@example.invalid", NextInterviewAt = _at }
                ]
            };

            var result = await Service().ExportApplicantReportAsync(new ApplicantReportQueryDTO { Status = 1 });
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            string xml = SheetXml(file);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal((ReportTexts.ApplicantReportFileName, ExcelWorkbookHelper.ContentType), (file.FileName, file.ContentType));
            Assert.Contains("Diocese Of Test", xml, StringComparison.Ordinal);
            Assert.Contains(ReportTexts.ApplicantReportTitle, xml, StringComparison.Ordinal);
            Assert.Contains("Filters: Status Applied", xml, StringComparison.Ordinal);
            Assert.Contains(ReportTexts.AppliedOn, xml, StringComparison.Ordinal);
            Assert.Contains("(UTC) by Ann Poster", xml, StringComparison.Ordinal);
            Assert.Contains("ada@example.invalid", xml, StringComparison.Ordinal);
            Assert.Contains(JobPortalMessages.NoticeApplicantFallback, xml, StringComparison.Ordinal);
            Assert.DoesNotContain("kid@example.invalid", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("wes@example.invalid", xml, StringComparison.Ordinal);
            Assert.Contains("=SUM(A1:A9)", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("<x:f>", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("<f>", xml, StringComparison.Ordinal);
            var log = Assert.Single(_logger.Entries);
            Assert.Equal((LogLevel.Information, "Account 7 exported report 2 with 3 rows."), (log.Level, log.Message));
        }

        [Fact]
        public async Task ExportApplicantReportAsync_NameSearch_WritesSearchByNameYesAndNeverTheText()
        {
            _repository.Applicants = new() { Result = (int)ReportStatus.Done, TotalCount = 1, Data = [new() { ApplicationId = 2, JobTitle = "Organist", HiringName = "Parish", ApplicantName = null, IsUnderAge = true, Status = 1, AppliedAt = _at, StatusChangedAt = _at }] };

            var result = await Service().ExportApplicantReportAsync(new ApplicantReportQueryDTO { Search = "  Kidsecret  " });
            string xml = SheetXml(Assert.IsType<FileDownloadResult>(result.ResultData));

            Assert.Equal("Search By Name: Yes", ReportTexts.SearchByNameUsed);
            Assert.Contains("Filters: Search By Name: Yes", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("Kidsecret", xml, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Kidsecret", string.Join(' ', _logger.Entries.Select(entry => entry.Message)), StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [MemberData(nameof(ExportRefusals))]
        public async Task ExportApplicantReportAsync_Refused_AnswersBeforeAnyWorkbookIsBuilt(int code, int status, string message)
        {
            _repository.Applicants = new() { Result = code, TotalCount = 10_001 };

            AssertRefused(await Service().ExportApplicantReportAsync(new ApplicantReportQueryDTO()), status, message);
            Assert.Equal(0, _repository.UnitNameReads);
        }

        [Fact]
        public async Task ExportApplicantReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().ExportApplicantReportAsync(new ApplicantReportQueryDTO()), ReportKind.Applicant);
        }

        [Fact]
        public async Task GetInterviewReportAsync_Done_ReturnsThePageWithTheTotal()
        {
            _repository.Interviews = new() { Result = (int)ReportStatus.Done, Data = [new() { InterviewId = 1, ApplicantName = "Kid", IsUnderAge = true }], TotalCount = 3 };

            var result = await Service().GetInterviewReportAsync(new InterviewReportQueryDTO { StartsFrom = _at, StartsTo = _at });
            var page = Assert.IsType<PagedResult<InterviewReportRowResult>>(result.ResultData);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(3, page.TotalCount);
            Assert.Equal("Kid", Assert.Single(page.Items).ApplicantName);
            Assert.Equal([false], _repository.ExportFlags);
        }

        [Theory]
        [MemberData(nameof(PageRefusals))]
        public async Task GetInterviewReportAsync_Refused_ReturnsTheMappedAnswer(int code, int status, string message)
        {
            _repository.Interviews = new() { Result = code };

            AssertRefused(await Service().GetInterviewReportAsync(new InterviewReportQueryDTO()), status, message);
        }

        [Fact]
        public async Task GetInterviewReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().GetInterviewReportAsync(new InterviewReportQueryDTO()), ReportKind.Interview);
        }

        [Fact]
        public async Task ExportInterviewReportAsync_Done_WritesUtcTimesTheTimeZoneAndNoMinorName()
        {
            _repository.Interviews = new()
            {
                Result = (int)ReportStatus.Done,
                TotalCount = 2,
                Data =
                [
                    new() { InterviewId = 1, JobTitle = "Organist", ApplicantName = "Kid", IsUnderAge = true, StartsAt = _at, TimeZoneId = "Europe/London", DurationMinutes = 30, Mode = 2, Status = 1, ProposedByName = "Ann Poster", ProposedAt = _at },
                    new() { InterviewId = 2, JobTitle = "Organist", ApplicantName = "Ada Adult", IsUnderAge = false, StartsAt = _at, TimeZoneId = "UTC", DurationMinutes = 30, Mode = 1, Status = (int)InterviewStatus.Cancelled, ProposedByName = "Ann Poster", ProposedAt = _at }
                ]
            };

            var result = await Service().ExportInterviewReportAsync(new InterviewReportQueryDTO { StartsFrom = _at, StartsTo = _at, Search = "Kid" });
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            string xml = SheetXml(file);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ReportTexts.InterviewReportFileName, file.FileName);
            Assert.Contains(ReportTexts.Starts, xml, StringComparison.Ordinal);
            Assert.Contains("Europe/London", xml, StringComparison.Ordinal);
            Assert.Contains("Online", xml, StringComparison.Ordinal);
            Assert.Contains("Canceled", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("Cancelled", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("Kid", xml, StringComparison.Ordinal);
            Assert.Contains(JobPortalMessages.NoticeApplicantFallback, xml, StringComparison.Ordinal);
            Assert.Equal(["Account 7 exported report 3 with 2 rows."], _logger.Entries.Select(entry => entry.Message));
        }

        [Theory]
        [MemberData(nameof(ExportRefusals))]
        public async Task ExportInterviewReportAsync_Refused_AnswersBeforeAnyWorkbookIsBuilt(int code, int status, string message)
        {
            _repository.Interviews = new() { Result = code, TotalCount = 10_001 };

            AssertRefused(await Service().ExportInterviewReportAsync(new InterviewReportQueryDTO()), status, message);
            Assert.Equal(0, _repository.UnitNameReads);
        }

        [Fact]
        public async Task ExportInterviewReportAsync_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;

            AssertFailed(await Service().ExportInterviewReportAsync(new InterviewReportQueryDTO()), ReportKind.Interview);
        }
    }
}
