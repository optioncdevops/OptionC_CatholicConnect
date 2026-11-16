namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="DirectoryReportController"/>: the class is protected by the token and the Member Directory feature (76); the four actions are GETs that
    /// call their service method once and map the status of the ResultArgs to the HTTP answer; the export answers the file itself on success.
    /// </summary>
    public class DirectoryReportControllerTests
    {
        private readonly FakeDirectoryReportService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DirectoryReportController Create()
        {
            return new DirectoryReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and feature 76; the four actions are GETs with a query-string argument and no action-level right.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDirectoryFeature()
        {
            var controller = typeof(DirectoryReportController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MemberDirectory, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(76, (int)ParishFeature.MemberDirectory);
            Assert.Equal([nameof(DirectoryReportController.GetDirectory), nameof(DirectoryReportController.PrintDirectory), nameof(DirectoryReportController.ExportDirectory), nameof(DirectoryReportController.GetDirectoryFamily)], actions);
            foreach (string action in actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }
        }

        /// <summary>Each action calls its service method once with its argument.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var query = new DirectoryQueryDTO { Type = DirectoryType.Clergy };

            await Create().GetDirectory(query);
            await Create().PrintDirectory(query);
            await Create().ExportDirectory(query);
            await Create().GetDirectoryFamily(4);

            Assert.Equal([nameof(IDirectoryReportService.GetDirectoryAsync), nameof(IDirectoryReportService.PrintDirectoryAsync), nameof(IDirectoryReportService.ExportDirectoryAsync), nameof(IDirectoryReportService.GetFamilyAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        /// <summary>GetDirectoryFamily maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDirectoryFamily_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetDirectoryFamily(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>PrintDirectory answers 422 with the envelope when there are too many rows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintDirectory_TooManyRows_Answers422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };

            var result = await Create().PrintDirectory(new DirectoryQueryDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        /// <summary>ExportDirectory answers the workbook itself on success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportDirectory_Success_AnswersTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [5], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Create().ExportDirectory(new DirectoryQueryDTO());

            Assert.Equal([5], Assert.IsType<FileContentResult>(result).FileContents);
        }
    }

    /// <summary>
    /// Hand-written fake of IDirectoryReportService: answers with the configured ResultArgs and records the method name and argument.
    /// </summary>
    public sealed class FakeDirectoryReportService: IDirectoryReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetDirectoryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDirectoryAsync(DirectoryQueryDTO query)
        {
            return Record(nameof(GetDirectoryAsync), query);
        }

        /// <summary>Records PrintDirectoryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintDirectoryAsync(DirectoryQueryDTO query)
        {
            return Record(nameof(PrintDirectoryAsync), query);
        }

        /// <summary>Records ExportDirectoryAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportDirectoryAsync(DirectoryQueryDTO query)
        {
            return Record(nameof(ExportDirectoryAsync), query);
        }

        /// <summary>Records GetFamilyAsync.</summary>
        /// <param name="familyId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyAsync(int familyId)
        {
            return Record(nameof(GetFamilyAsync), familyId);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }
}
