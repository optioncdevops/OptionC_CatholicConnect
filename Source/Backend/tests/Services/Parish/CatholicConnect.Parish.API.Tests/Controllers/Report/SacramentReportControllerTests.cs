namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="SacramentReportController"/>: the class needs a token and each action the right of its own report (79 to 83); every action is a GET
    /// with the range query from the query string, calls its service method once with that query and maps the status of the ResultArgs to the HTTP answer; an
    /// Export answers the file itself on success.
    /// </summary>
    public class SacramentReportControllerTests
    {
        private readonly FakeSacramentReportService _service = new();

        /// <summary>The fifteen actions with their feature.</summary>
        public static TheoryData<string, ParishFeature> Actions { get; } = new()
        {
            { nameof(SacramentReportController.GetBaptismReport), ParishFeature.BaptismReport },
            { nameof(SacramentReportController.PrintBaptismReport), ParishFeature.BaptismReport },
            { nameof(SacramentReportController.ExportBaptismReport), ParishFeature.BaptismReport },
            { nameof(SacramentReportController.GetEucharistReport), ParishFeature.EucharistReport },
            { nameof(SacramentReportController.PrintEucharistReport), ParishFeature.EucharistReport },
            { nameof(SacramentReportController.ExportEucharistReport), ParishFeature.EucharistReport },
            { nameof(SacramentReportController.GetConfirmationReport), ParishFeature.ConfirmationReport },
            { nameof(SacramentReportController.PrintConfirmationReport), ParishFeature.ConfirmationReport },
            { nameof(SacramentReportController.ExportConfirmationReport), ParishFeature.ConfirmationReport },
            { nameof(SacramentReportController.GetMatrimonyReport), ParishFeature.MatrimonyReport },
            { nameof(SacramentReportController.PrintMatrimonyReport), ParishFeature.MatrimonyReport },
            { nameof(SacramentReportController.ExportMatrimonyReport), ParishFeature.MatrimonyReport },
            { nameof(SacramentReportController.GetFuneralReport), ParishFeature.FuneralReport },
            { nameof(SacramentReportController.PrintFuneralReport), ParishFeature.FuneralReport },
            { nameof(SacramentReportController.ExportFuneralReport), ParishFeature.FuneralReport }
        };

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SacramentReportController Create()
        {
            return new SacramentReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>Invokes an action by name with a new range query.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The query passed and the answer.</returns>
        private async Task<(object Query, IActionResult Result)> Invoke(string action)
        {
            var method = typeof(SacramentReportController).GetMethod(action)!;
            object query = new ReportRangeQueryDTO();
            var result = await (Task<IActionResult>)method.Invoke(Create(), [query])!;
            return (query, result);
        }

        /// <summary>The class needs a token and no class-level feature; the fifteen actions are GETs with their own feature and a query-string range query.</summary>
        [Fact]
        public void Class_RequiresATokenAndEachActionItsFeature()
        {
            var controller = typeof(SacramentReportController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(controller.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(Actions.Select(row => (string)row[0]), actions);
            foreach (object[] row in Actions)
            {
                string action = (string)row[0];
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
                Assert.Equal((ParishFeature)row[1], Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action)).Feature);
                var parameter = controller.GetMethod(action)!.GetParameters().Single();
                Assert.Equal(typeof(ReportRangeQueryDTO), parameter.ParameterType);
                Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>());
            }

            Assert.Equal([79, 80, 81, 82, 83], new[] { ParishFeature.BaptismReport, ParishFeature.EucharistReport, ParishFeature.ConfirmationReport, ParishFeature.MatrimonyReport, ParishFeature.FuneralReport }.Select(feature => (int)feature));
        }

        /// <summary>Each action calls its service method once with the query it received.</summary>
        /// <param name="action">The action.</param>
        /// <param name="feature">The feature (not used here).</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_CallsItsServiceMethodWithTheQuery(string action, ParishFeature feature)
        {
            _ = feature;

            var (query, _) = await Invoke(action);

            Assert.Equal([action + "Async"], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>A Get or Print maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task PrintBaptismReport_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var (_, result) = await Invoke(nameof(SacramentReportController.PrintBaptismReport));

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>An Export answers the workbook itself on success.</summary>
        /// <param name="action">The export action.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(SacramentReportController.ExportBaptismReport))]
        [InlineData(nameof(SacramentReportController.ExportEucharistReport))]
        [InlineData(nameof(SacramentReportController.ExportConfirmationReport))]
        [InlineData(nameof(SacramentReportController.ExportMatrimonyReport))]
        [InlineData(nameof(SacramentReportController.ExportFuneralReport))]
        public async Task Export_Success_AnswersTheFile(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var (_, result) = await Invoke(action);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([1, 2], file.FileContents);
        }

        /// <summary>An Export refused answers the envelope with the status (422 too many rows).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_TooManyRows_Answers422WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };

            var (_, result) = await Invoke(nameof(SacramentReportController.ExportFuneralReport));

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentReportService: answers with the configured ResultArgs and records the method name and argument.
    /// </summary>
    public sealed class FakeSacramentReportService: ISacramentReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetBaptismReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBaptismReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetBaptismReportAsync), query);
        }

        /// <summary>Records PrintBaptismReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintBaptismReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintBaptismReportAsync), query);
        }

        /// <summary>Records ExportBaptismReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportBaptismReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportBaptismReportAsync), query);
        }

        /// <summary>Records GetEucharistReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEucharistReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetEucharistReportAsync), query);
        }

        /// <summary>Records PrintEucharistReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintEucharistReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintEucharistReportAsync), query);
        }

        /// <summary>Records ExportEucharistReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportEucharistReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportEucharistReportAsync), query);
        }

        /// <summary>Records GetConfirmationReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConfirmationReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetConfirmationReportAsync), query);
        }

        /// <summary>Records PrintConfirmationReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintConfirmationReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintConfirmationReportAsync), query);
        }

        /// <summary>Records ExportConfirmationReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportConfirmationReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportConfirmationReportAsync), query);
        }

        /// <summary>Records GetMatrimonyReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMatrimonyReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetMatrimonyReportAsync), query);
        }

        /// <summary>Records PrintMatrimonyReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintMatrimonyReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintMatrimonyReportAsync), query);
        }

        /// <summary>Records ExportMatrimonyReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportMatrimonyReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportMatrimonyReportAsync), query);
        }

        /// <summary>Records GetFuneralReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFuneralReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetFuneralReportAsync), query);
        }

        /// <summary>Records PrintFuneralReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintFuneralReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintFuneralReportAsync), query);
        }

        /// <summary>Records ExportFuneralReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportFuneralReportAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportFuneralReportAsync), query);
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
