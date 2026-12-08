namespace CatholicConnect.JobPortal.API.Tests.Controllers.Report
{
    /// <summary>
    /// Hand-written fake of IReportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeReportService: IReportService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetJobReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobReportAsync(JobReportQueryDTO query)
        {
            return Record(nameof(GetJobReportAsync), query);
        }

        /// <summary>Records ExportJobReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportJobReportAsync(JobReportQueryDTO query)
        {
            return Record(nameof(ExportJobReportAsync), query);
        }

        /// <summary>Records GetApplicantReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicantReportAsync(ApplicantReportQueryDTO query)
        {
            return Record(nameof(GetApplicantReportAsync), query);
        }

        /// <summary>Records ExportApplicantReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportApplicantReportAsync(ApplicantReportQueryDTO query)
        {
            return Record(nameof(ExportApplicantReportAsync), query);
        }

        /// <summary>Records GetInterviewReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInterviewReportAsync(InterviewReportQueryDTO query)
        {
            return Record(nameof(GetInterviewReportAsync), query);
        }

        /// <summary>Records ExportInterviewReportAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportInterviewReportAsync(InterviewReportQueryDTO query)
        {
            return Record(nameof(ExportInterviewReportAsync), query);
        }

        /// <summary>Records one call with its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object input)
        {
            Calls.Add(name);
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="ReportController"/> (PHASE.md section 3, U9-02): the class needs a token and a current Poster; every action is a GET with its catalog
    /// name; the three exports carry the export rate policy and the three pages the page rate policy (review fix S3); an export answers the file (with its name and nosniff) and a refusal stays JSON (404, 422).
    /// </summary>
    public class ReportControllerTests
    {
        private readonly FakeReportService _service = new();

        /// <summary>Builds a controller with an HTTP context, so a file answer can set its headers.</summary>
        /// <returns>The controller.</returns>
        private ReportController Controller()
        {
            return new ReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(ReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(ReportController).GetCustomAttribute<PosterAccessAttribute>());
        }

        [Theory]
        [InlineData(nameof(ReportController.GetJobReport), ReportActionName.GetJobReport, false)]
        [InlineData(nameof(ReportController.ExportJobReport), ReportActionName.ExportJobReport, true)]
        [InlineData(nameof(ReportController.GetApplicantReport), ReportActionName.GetApplicantReport, false)]
        [InlineData(nameof(ReportController.ExportApplicantReport), ReportActionName.ExportApplicantReport, true)]
        [InlineData(nameof(ReportController.GetInterviewReport), ReportActionName.GetInterviewReport, false)]
        [InlineData(nameof(ReportController.ExportInterviewReport), ReportActionName.ExportInterviewReport, true)]
        public void Action_IsAGetWithItsNameAndItsRatePolicy(string action, string name, bool export)
        {
            Assert.Equal("GET", Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ReportController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ReportController), action)).Name);
            Assert.Equal([export ? PublicRateLimit.ReportExportPolicy : PublicRateLimit.ReportPagePolicy], ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(ReportController), action).Select(policy => policy.PolicyName));
        }

        [Fact]
        public async Task Pages_ServiceSucceeds_Return200AndPassTheQuery()
        {
            var controller = Controller();
            var jobs = new JobReportQueryDTO { State = 3 };
            var applicants = new ApplicantReportQueryDTO { JobId = 4 };
            var interviews = new InterviewReportQueryDTO { Mode = 2 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobReport(jobs)));
            Assert.Same(jobs, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetApplicantReport(applicants)));
            Assert.Same(applicants, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetInterviewReport(interviews)));
            Assert.Same(interviews, _service.LastArgument);
        }

        [Fact]
        public async Task Exports_ServiceSucceeds_AnswerTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", FileName = "JobReport.xlsx" } };
            var controller = Controller();

            foreach (var result in new[] { await controller.ExportJobReport(new JobReportQueryDTO()), await controller.ExportApplicantReport(new ApplicantReportQueryDTO()), await controller.ExportInterviewReport(new InterviewReportQueryDTO()) })
            {
                var file = Assert.IsType<FileContentResult>(result);
                Assert.Equal("JobReport.xlsx", file.FileDownloadName);
            }

            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(["ExportJobReportAsync", "ExportApplicantReportAsync", "ExportInterviewReportAsync"], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Exports_ServiceRefuses_AnswerJsonWithTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "Too many rows to export. Narrow the filters." };
            var controller = Controller();

            var result = await controller.ExportApplicantReport(new ApplicantReportQueryDTO());

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Equal(status, ActionResults.StatusOf(await controller.GetApplicantReport(new ApplicantReportQueryDTO())));
        }
    }
}
