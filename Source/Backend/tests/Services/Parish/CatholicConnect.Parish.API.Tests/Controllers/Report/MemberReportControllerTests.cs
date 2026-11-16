namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="MemberReportController"/>: the class needs a token and each action the right of its own report (72, 74, 96, 77); every action is a GET
    /// with the query from the query string, calls its service method once with that query and maps the status of the ResultArgs to the HTTP answer; an Export
    /// answers the file itself on success.
    /// </summary>
    public class MemberReportControllerTests
    {
        private readonly FakeMemberReportService _service = new();

        /// <summary>The twelve actions with their feature.</summary>
        public static TheoryData<string, ParishFeature> Actions { get; } = new()
        {
            { nameof(MemberReportController.GetBirthdays), ParishFeature.BirthdayReport },
            { nameof(MemberReportController.PrintBirthdays), ParishFeature.BirthdayReport },
            { nameof(MemberReportController.ExportBirthdays), ParishFeature.BirthdayReport },
            { nameof(MemberReportController.GetRegisteredMembers), ParishFeature.MemberStatistics },
            { nameof(MemberReportController.PrintRegisteredMembers), ParishFeature.MemberStatistics },
            { nameof(MemberReportController.ExportRegisteredMembers), ParishFeature.MemberStatistics },
            { nameof(MemberReportController.GetParishMembers), ParishFeature.ParishMemberReport },
            { nameof(MemberReportController.PrintParishMembers), ParishFeature.ParishMemberReport },
            { nameof(MemberReportController.ExportParishMembers), ParishFeature.ParishMemberReport },
            { nameof(MemberReportController.GetMemberNotes), ParishFeature.MemberNotesReport },
            { nameof(MemberReportController.PrintMemberNotes), ParishFeature.MemberNotesReport },
            { nameof(MemberReportController.ExportMemberNotes), ParishFeature.MemberNotesReport }
        };

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MemberReportController Create()
        {
            return new MemberReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>Invokes an action by name with a new query of its parameter type.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The query passed and the answer.</returns>
        private async Task<(object Query, IActionResult Result)> Invoke(string action)
        {
            var method = typeof(MemberReportController).GetMethod(action)!;
            object query = Activator.CreateInstance(method.GetParameters().Single().ParameterType)!;
            var result = await (Task<IActionResult>)method.Invoke(Create(), [query])!;
            return (query, result);
        }

        /// <summary>The class needs a token and no class-level feature; the twelve actions are GETs with their own feature and a query-string query.</summary>
        [Fact]
        public void Class_RequiresATokenAndEachActionItsFeature()
        {
            var controller = typeof(MemberReportController);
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
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            Assert.Equal([72, 74, 96, 77], new[] { ParishFeature.BirthdayReport, ParishFeature.MemberStatistics, ParishFeature.ParishMemberReport, ParishFeature.MemberNotesReport }.Select(feature => (int)feature));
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
        public async Task PrintBirthdays_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var (_, result) = await Invoke(nameof(MemberReportController.PrintBirthdays));

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>An Export answers the workbook itself on success.</summary>
        /// <param name="action">The export action.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(MemberReportController.ExportBirthdays))]
        [InlineData(nameof(MemberReportController.ExportRegisteredMembers))]
        [InlineData(nameof(MemberReportController.ExportParishMembers))]
        [InlineData(nameof(MemberReportController.ExportMemberNotes))]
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

            var (_, result) = await Invoke(nameof(MemberReportController.ExportMemberNotes));

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberReportService: answers with the configured ResultArgs and records the method name and argument.
    /// </summary>
    public sealed class FakeMemberReportService: IMemberReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetBirthdaysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBirthdaysAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetBirthdaysAsync), query);
        }

        /// <summary>Records PrintBirthdaysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintBirthdaysAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintBirthdaysAsync), query);
        }

        /// <summary>Records ExportBirthdaysAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportBirthdaysAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportBirthdaysAsync), query);
        }

        /// <summary>Records GetRegisteredMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegisteredMembersAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetRegisteredMembersAsync), query);
        }

        /// <summary>Records PrintRegisteredMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintRegisteredMembersAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintRegisteredMembersAsync), query);
        }

        /// <summary>Records ExportRegisteredMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportRegisteredMembersAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportRegisteredMembersAsync), query);
        }

        /// <summary>Records GetParishMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishMembersAsync(ParishMemberReportQueryDTO query)
        {
            return Record(nameof(GetParishMembersAsync), query);
        }

        /// <summary>Records PrintParishMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintParishMembersAsync(ParishMemberReportQueryDTO query)
        {
            return Record(nameof(PrintParishMembersAsync), query);
        }

        /// <summary>Records ExportParishMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportParishMembersAsync(ParishMemberReportQueryDTO query)
        {
            return Record(nameof(ExportParishMembersAsync), query);
        }

        /// <summary>Records GetMemberNotesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberNotesAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(GetMemberNotesAsync), query);
        }

        /// <summary>Records PrintMemberNotesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintMemberNotesAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(PrintMemberNotesAsync), query);
        }

        /// <summary>Records ExportMemberNotesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportMemberNotesAsync(ReportRangeQueryDTO query)
        {
            return Record(nameof(ExportMemberNotesAsync), query);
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
