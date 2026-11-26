namespace CatholicConnect.Report.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="ReportController"/>: the class requires a token, each action has its verb, calls its service method once and maps the
    /// ResultArgs to the HTTP answer, and an export answers the file itself (named, or unnamed for print preview).
    /// </summary>
    public sealed class ReportControllerTests
    {
        /// <summary>
        /// Hand-written fake of IReportService: records the calls and returns the answer the test set.
        /// </summary>
        private sealed class FakeReportService: IReportService
        {
            /// <summary>Gets or sets the answer of every call.</summary>
            public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

            /// <summary>Gets the names of the methods called, in order.</summary>
            public List<string> Calls { get; } = [];

            /// <summary>Gets the export input received, or null.</summary>
            public ReportExportDTO? Input { get; private set; }

            /// <summary>Gets the cancellation token received by the export.</summary>
            public CancellationToken Token { get; private set; }

            /// <summary>
            /// Records the call and returns Answer.
            /// </summary>
            /// <returns>Answer.</returns>
            public Task<ResultArgs> GetReportsAsync()
            {
                Calls.Add(nameof(GetReportsAsync));
                return Task.FromResult(Answer);
            }

            /// <summary>
            /// Records the call with its input and token and returns Answer.
            /// </summary>
            /// <param name="input">The export input.</param>
            /// <param name="cancellationToken">The request token.</param>
            /// <returns>Answer.</returns>
            public Task<ResultArgs> ExportReportAsync(ReportExportDTO input, CancellationToken cancellationToken)
            {
                Calls.Add(nameof(ExportReportAsync));
                Input = input;
                Token = cancellationToken;
                return Task.FromResult(Answer);
            }
        }

        private readonly FakeReportService _service = new();

        private ReportController Controller()
        {
            return new ReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_Attributes_RequireAToken()
        {
            Assert.NotNull(typeof(ReportController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void Actions_Attributes_HaveTheExpectedVerbsAndBinding()
        {
            Assert.NotNull(typeof(ReportController).GetMethod(nameof(ReportController.GetReports))!.GetCustomAttribute<HttpGetAttribute>());
            var export = typeof(ReportController).GetMethod(nameof(ReportController.ExportReport))!;
            Assert.NotNull(export.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(export.GetParameters()[0].GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public void ExportRequest_Properties_CarryNoScopeOrUser()
        {
            string[] names = [.. typeof(ReportExportDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("OrganizationId", names);
            Assert.DoesNotContain("UserId", names);
        }

        [Fact]
        public async Task GetReports_ServiceSucceeds_ReturnsOkWithTheBody()
        {
            var result = await Controller().GetReports();

            Assert.Same(_service.Answer, Assert.IsType<OkObjectResult>(result).Value);
            Assert.Equal([nameof(IReportService.GetReportsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetReports_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetReports();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task ExportReport_ServiceReturnsAFile_ReturnsTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "application/pdf", FileName = "Report.pdf" } };
            var input = new ReportExportDTO { ReportKey = "Test.Parish" };
            using var source = new CancellationTokenSource();
            var controller = Controller();

            var result = await controller.ExportReport(input, source.Token);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal("Report.pdf", file.FileDownloadName);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Same(input, _service.Input);
            Assert.Equal(source.Token, _service.Token);
            Assert.Equal([nameof(IReportService.ExportReportAsync)], _service.Calls);
        }

        [Fact]
        public async Task ExportReport_FileWithoutName_ReturnsItForTheBrowserToShow()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf" } };

            var result = await Controller().ExportReport(new ReportExportDTO(), CancellationToken.None);

            Assert.True(string.IsNullOrEmpty(Assert.IsType<FileContentResult>(result).FileDownloadName));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ExportReport_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ReportMessages.ReportNotFound };

            var result = await Controller().ExportReport(new ReportExportDTO(), CancellationToken.None);

            var body = Assert.IsAssignableFrom<ObjectResult>(result);
            Assert.Equal(status, body.StatusCode);
            Assert.Same(_service.Answer, body.Value);
        }
    }
}
