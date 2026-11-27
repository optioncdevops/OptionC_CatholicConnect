namespace CatholicConnect.Donor.API.Tests.Controllers.SurveyReport
{
    /// <summary>
    /// Tests of SurveyReportController: a token and the Admin or SuperAdmin role on the class (the legacy report APIs had no scope, defect 1),
    /// every action a GET, the service call, the status mapping and the Excel file.
    /// </summary>
    public class SurveyReportControllerTests
    {
        private readonly FakeSurveyReportService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyReportController Controller()
        {
            return new SurveyReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin or SuperAdmin role; every action is a GET and none is anonymous.</summary>
        [Fact]
        public void Class_IsAdminOrSuperAdminWithGets()
        {
            var actions = typeof(SurveyReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(SurveyReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin, DonorRole.SuperAdmin], typeof(SurveyReportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        /// <summary>Every action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var filter = new SurveyReportFilterDTO { SurveyId = 4 };

            IActionResult[] results = [await Controller().GetSurveys(), await Controller().GetSummary(filter), await Controller().GetRespondents(new SurveyRespondentQueryDTO { SurveyId = 4 })];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ISurveyReportService.GetSurveysAsync), nameof(ISurveyReportService.GetSummaryAsync), nameof(ISurveyReportService.GetRespondentsAsync)], _service.Calls);
        }

        /// <summary>Export answers the workbook as a file, and a refusal as its status.</summary>
        [Fact]
        public async Task Export_File_IsReturned()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = SurveyLimits.ExportContentType, FileName = SurveyLimits.ExportFileName } };
            var file = Assert.IsType<FileContentResult>(await Controller().Export(new SurveyReportFilterDTO { SurveyId = 4 }));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(SurveyLimits.ExportContentType, file.ContentType);
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().Export(new SurveyReportFilterDTO { SurveyId = 4 })));
        }
    }
}
