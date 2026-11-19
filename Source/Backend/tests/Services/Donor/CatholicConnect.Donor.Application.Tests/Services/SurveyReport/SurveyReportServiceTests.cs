namespace CatholicConnect.Donor.Application.Tests.Services.SurveyReport
{
    /// <summary>
    /// Tests of SurveyReportService: the picker, the summary and the respondents (404 out of scope), the Excel export (a real workbook with the
    /// Summary and Answers sheets, the removed question marked, the option texts of a choice answer), and a 500 for every exception.
    /// </summary>
    public class SurveyReportServiceTests
    {
        private readonly FakeSurveyReportRepository _repository = new();

        /// <summary>Builds the service as an Admin of organisation 1040 with the real workbook builder.</summary>
        /// <returns>The service.</returns>
        private SurveyReportService Service()
        {
            return new SurveyReportService(_repository, new ExcelWorkbookService(), new UserContextData { UserId = 12, OrganizationId = 1040, RoleId = 2 }, NullLogger<SurveyReportService>.Instance);
        }

        /// <summary>The reads answer 200 in scope and 404 out of scope.</summary>
        [Fact]
        public async Task Reads_ScopeDecidesTheStatus()
        {
            var surveys = await Service().GetSurveysAsync();
            var summary = await Service().GetSummaryAsync(new SurveyReportFilterDTO { SurveyId = 4 });
            var respondents = await Service().GetRespondentsAsync(new SurveyRespondentQueryDTO { SurveyId = 4 });
            _repository.InScope = false;
            var noSummary = await Service().GetSummaryAsync(new SurveyReportFilterDTO { SurveyId = 99 });
            var noRespondents = await Service().GetRespondentsAsync(new SurveyRespondentQueryDTO { SurveyId = 99 });

            Assert.Equal(ErrorCodes.Success, surveys.StatusCode);
            Assert.Equal(ErrorCodes.Success, summary.StatusCode);
            Assert.Equal(ErrorCodes.Success, respondents.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, noSummary.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, noRespondents.StatusMessage);
        }

        /// <summary>The export is an .xlsx workbook (a zip package) with its file name and media type; the Summary sheet marks the removed question.</summary>
        [Fact]
        public async Task ExportAsync_InScope_BuildsTheWorkbook()
        {
            var result = await Service().ExportAsync(new SurveyReportFilterDTO { SurveyId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(SurveyLimits.ExportFileName, file.FileName);
            Assert.Equal(SurveyLimits.ExportContentType, file.ContentType);
            Assert.Equal((byte)'P', file.Content[0]);
            Assert.Equal((byte)'K', file.Content[1]);
            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 3, 4);
            Assert.Contains(sheet.Rows, row => row.Contains("Venue (Removed)"));
            Assert.Contains(sheet.Rows, row => row.Contains("Good - 1 (100.00%)"));
        }

        /// <summary>The export out of scope answers 404; an exception answers 500 for every method.</summary>
        [Fact]
        public async Task ExportAndExceptions_MapToTheirStatus()
        {
            _repository.InScope = false;
            Assert.Equal(ErrorCodes.NotFound, (await Service().ExportAsync(new SurveyReportFilterDTO { SurveyId = 99 })).StatusCode);

            _repository.Throws = true;
            ResultArgs[] results = [await Service().GetSurveysAsync(), await Service().GetSummaryAsync(new SurveyReportFilterDTO()), await Service().GetRespondentsAsync(new SurveyRespondentQueryDTO()), await Service().ExportAsync(new SurveyReportFilterDTO())];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }
    }
}
