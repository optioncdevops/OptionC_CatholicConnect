namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="CustomReportController"/>: the class needs a token and the right on feature 70; the reads are GETs from the query string, the save a
    /// POST and the update a PUT from the body, the delete a DELETE; every action calls its service method once with its argument and maps the status of the
    /// ResultArgs to the HTTP answer; the export answers the file itself on success.
    /// </summary>
    public class CustomReportControllerTests
    {
        private readonly FakeCustomReportService _service = new();

        /// <summary>The ten actions with their verb and the service method each calls.</summary>
        public static TheoryData<string, Type, string> Actions { get; } = new()
        {
            { nameof(CustomReportController.GetCustomReportColumns), typeof(HttpGetAttribute), nameof(ICustomReportService.GetColumnsAsync) },
            { nameof(CustomReportController.GetCustomReports), typeof(HttpGetAttribute), nameof(ICustomReportService.GetReportsAsync) },
            { nameof(CustomReportController.GetCustomReport), typeof(HttpGetAttribute), nameof(ICustomReportService.GetReportAsync) },
            { nameof(CustomReportController.PreviewCustomReport), typeof(HttpGetAttribute), nameof(ICustomReportService.PreviewReportAsync) },
            { nameof(CustomReportController.RunCustomReport), typeof(HttpGetAttribute), nameof(ICustomReportService.RunReportAsync) },
            { nameof(CustomReportController.PrintCustomReport), typeof(HttpGetAttribute), nameof(ICustomReportService.PrintReportAsync) },
            { nameof(CustomReportController.ExportCustomReport), typeof(HttpGetAttribute), nameof(ICustomReportService.ExportReportAsync) },
            { nameof(CustomReportController.SaveCustomReport), typeof(HttpPostAttribute), nameof(ICustomReportService.SaveReportAsync) },
            { nameof(CustomReportController.UpdateCustomReport), typeof(HttpPutAttribute), nameof(ICustomReportService.UpdateReportAsync) },
            { nameof(CustomReportController.DeleteCustomReport), typeof(HttpDeleteAttribute), nameof(ICustomReportService.DeleteReportAsync) }
        };

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private CustomReportController Create()
        {
            return new CustomReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>Invokes an action by name with a new argument of its parameter type (7 for an int, Staff for the type).</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The argument passed and the answer.</returns>
        private async Task<(object Argument, IActionResult Result)> Invoke(string action)
        {
            var method = typeof(CustomReportController).GetMethod(action)!;
            var type = method.GetParameters().Single().ParameterType;
            object argument = type == typeof(int) ? 7 : type == typeof(CustomReportType) ? CustomReportType.Staff : Activator.CreateInstance(type)!;
            var result = await (Task<IActionResult>)method.Invoke(Create(), [argument])!;
            return (argument, result);
        }

        /// <summary>The class needs a token and the Custom Reports right; the actions have their verbs and binding sources.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            var controller = typeof(CustomReportController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.CustomReports, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(70, (int)ParishFeature.CustomReports);
            Assert.Equal(Actions.Select(row => (string)row[0]).Order(), actions.Order());
            foreach (object[] row in Actions)
            {
                var method = controller.GetMethod((string)row[0])!;
                Assert.NotNull(method.GetCustomAttribute((Type)row[1]));
                var parameter = method.GetParameters().Single();
                bool fromBody = (Type)row[1] == typeof(HttpPostAttribute) || (Type)row[1] == typeof(HttpPutAttribute);
                Assert.Equal(fromBody, parameter.GetCustomAttribute<FromBodyAttribute>() is not null);
                Assert.Equal(!fromBody, parameter.GetCustomAttribute<FromQueryAttribute>() is not null);
            }
        }

        /// <summary>Each action calls its service method once with the argument it received.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute (not used here).</param>
        /// <param name="serviceMethod">The service method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_CallsItsServiceMethod(string action, Type verb, string serviceMethod)
        {
            ArgumentNullException.ThrowIfNull(verb);

            var (argument, _) = await Invoke(action);

            Assert.Equal([serviceMethod], _service.Calls);
            Assert.Equal(argument, _service.LastArgument);
        }

        /// <summary>The service status is mapped to the HTTP answer with the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveCustomReport_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var (_, result) = await Invoke(nameof(CustomReportController.SaveCustomReport));

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The export answers the workbook itself on success and the envelope on a refusal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportCustomReport_AnswersTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };
            var (_, file) = await Invoke(nameof(CustomReportController.ExportCustomReport));
            Assert.Equal([1, 2], Assert.IsType<FileContentResult>(file).FileContents);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };
            var (_, refused) = await Invoke(nameof(CustomReportController.ExportCustomReport));
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }
    }

    /// <summary>
    /// Hand-written fake of ICustomReportService: answers with the configured ResultArgs and records the method name and argument.
    /// </summary>
    public sealed class FakeCustomReportService: ICustomReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetColumnsAsync.</summary>
        /// <param name="reportType">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetColumnsAsync(CustomReportType reportType)
        {
            return Record(nameof(GetColumnsAsync), reportType);
        }

        /// <summary>Records GetReportsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReportsAsync(CustomReportListQueryDTO query)
        {
            return Record(nameof(GetReportsAsync), query);
        }

        /// <summary>Records GetReportAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReportAsync(int id)
        {
            return Record(nameof(GetReportAsync), id);
        }

        /// <summary>Records SaveReportAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveReportAsync(CustomReportDTO input)
        {
            return Record(nameof(SaveReportAsync), input);
        }

        /// <summary>Records UpdateReportAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateReportAsync(CustomReportUpdateDTO input)
        {
            return Record(nameof(UpdateReportAsync), input);
        }

        /// <summary>Records DeleteReportAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteReportAsync(int id)
        {
            return Record(nameof(DeleteReportAsync), id);
        }

        /// <summary>Records PreviewReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PreviewReportAsync(CustomReportPreviewQueryDTO query)
        {
            return Record(nameof(PreviewReportAsync), query);
        }

        /// <summary>Records RunReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RunReportAsync(CustomReportRunQueryDTO query)
        {
            return Record(nameof(RunReportAsync), query);
        }

        /// <summary>Records PrintReportAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintReportAsync(int id)
        {
            return Record(nameof(PrintReportAsync), id);
        }

        /// <summary>Records ExportReportAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportReportAsync(int id)
        {
            return Record(nameof(ExportReportAsync), id);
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
