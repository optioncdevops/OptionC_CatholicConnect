namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="ParishReportController"/>: the class needs a token and each action the right of its own report (73, 95, 97); every action is a GET
    /// with its argument from the query string, calls its service method once and maps the status of the ResultArgs to the HTTP answer; an Export answers the
    /// file itself on success.
    /// </summary>
    public class ParishReportControllerTests
    {
        private readonly FakeParishReportService _service = new();

        /// <summary>The eleven actions with their feature.</summary>
        public static TheoryData<string, ParishFeature> Actions { get; } = new()
        {
            { nameof(ParishReportController.GetFamilyStatisticsOptions), ParishFeature.FamilyStatistics },
            { nameof(ParishReportController.GetFamilyStatistics), ParishFeature.FamilyStatistics },
            { nameof(ParishReportController.PrintFamilyStatistics), ParishFeature.FamilyStatistics },
            { nameof(ParishReportController.ExportFamilyStatistics), ParishFeature.FamilyStatistics },
            { nameof(ParishReportController.GetMinistryOptions), ParishFeature.Tags },
            { nameof(ParishReportController.GetMinistryMembers), ParishFeature.Tags },
            { nameof(ParishReportController.PrintMinistryMembers), ParishFeature.Tags },
            { nameof(ParishReportController.ExportMinistryMembers), ParishFeature.Tags },
            { nameof(ParishReportController.GetMinistries), ParishFeature.ParishMinistryReport },
            { nameof(ParishReportController.PrintMinistries), ParishFeature.ParishMinistryReport },
            { nameof(ParishReportController.ExportMinistries), ParishFeature.ParishMinistryReport }
        };

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ParishReportController Create()
        {
            return new ParishReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and no class-level feature; the eleven actions are GETs with their own feature and their argument from the query string.</summary>
        [Fact]
        public void Class_RequiresATokenAndEachActionItsFeature()
        {
            var controller = typeof(ParishReportController);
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
                Assert.All(controller.GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
            }

            Assert.Equal([73, 95, 97], new[] { ParishFeature.FamilyStatistics, ParishFeature.Tags, ParishFeature.ParishMinistryReport }.Select(feature => (int)feature));
        }

        /// <summary>Each action calls its service method once with the argument it received.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodsWithTheirArguments()
        {
            var statistics = new FamilyStatisticsQueryDTO { Year = 2025, ChurchId = 3 };
            var members = new MinistryMemberReportQueryDTO { Kind = MinistryKind.Council, MinistryId = 9 };
            var ministries = new MinistryReportQueryDTO { Kind = MinistryKind.Community };

            await Create().GetFamilyStatisticsOptions();
            await Create().GetFamilyStatistics(statistics);
            await Create().PrintFamilyStatistics(statistics);
            await Create().ExportFamilyStatistics(statistics);
            await Create().GetMinistryOptions(MinistryKind.Council);
            await Create().GetMinistryMembers(members);
            await Create().PrintMinistryMembers(members);
            await Create().ExportMinistryMembers(members);
            await Create().GetMinistries(ministries);
            await Create().PrintMinistries(ministries);
            await Create().ExportMinistries(ministries);

            Assert.Equal(
            [
                nameof(IParishReportService.GetFamilyStatisticsOptionsAsync), nameof(IParishReportService.GetFamilyStatisticsAsync), nameof(IParishReportService.PrintFamilyStatisticsAsync),
                nameof(IParishReportService.ExportFamilyStatisticsAsync), nameof(IParishReportService.GetMinistryOptionsAsync), nameof(IParishReportService.GetMinistryMembersAsync),
                nameof(IParishReportService.PrintMinistryMembersAsync), nameof(IParishReportService.ExportMinistryMembersAsync), nameof(IParishReportService.GetMinistriesAsync),
                nameof(IParishReportService.PrintMinistriesAsync), nameof(IParishReportService.ExportMinistriesAsync)
            ], _service.Calls);
            Assert.Equal([null, statistics, statistics, statistics, MinistryKind.Council, members, members, members, ministries, ministries, ministries], _service.Arguments);
        }

        /// <summary>GetFamilyStatistics maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetFamilyStatistics_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetFamilyStatistics(new FamilyStatisticsQueryDTO { Year = 2025 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>GetMinistryOptions answers 400 when the service refuses the kind.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMinistryOptions_BadRequest_Answers400()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = "x" };

            var result = await Create().GetMinistryOptions((MinistryKind)3);

            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(result));
        }

        /// <summary>PrintMinistryMembers answers 422 with the envelope when there are too many rows, and 404 when the ministry is not found.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task PrintMinistryMembers_Refusal_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().PrintMinistryMembers(new MinistryMemberReportQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>The three exports answer the workbook itself on success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_Success_AnswerTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [7], ContentType = ExcelWorkbookHelper.ContentType } };

            var statistics = await Create().ExportFamilyStatistics(new FamilyStatisticsQueryDTO { Year = 2025 });
            var members = await Create().ExportMinistryMembers(new MinistryMemberReportQueryDTO());
            var ministries = await Create().ExportMinistries(new MinistryReportQueryDTO());

            Assert.Equal([7], Assert.IsType<FileContentResult>(statistics).FileContents);
            Assert.Equal([7], Assert.IsType<FileContentResult>(members).FileContents);
            Assert.Equal([7], Assert.IsType<FileContentResult>(ministries).FileContents);
        }

        /// <summary>An export refused by the service answers the envelope with its status.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportMinistries_TooManyRows_Answers422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };

            var result = await Create().ExportMinistries(new MinistryReportQueryDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }

    /// <summary>
    /// Hand-written fake of IParishReportService: answers with the configured ResultArgs and records the method names and arguments.
    /// </summary>
    public sealed class FakeParishReportService: IParishReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the arguments received, in order (null for a call without one).</summary>
        public List<object?> Arguments { get; } = [];

        /// <summary>Records GetFamilyStatisticsOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyStatisticsOptionsAsync()
        {
            return Record(nameof(GetFamilyStatisticsOptionsAsync), null);
        }

        /// <summary>Records GetFamilyStatisticsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
        {
            return Record(nameof(GetFamilyStatisticsAsync), query);
        }

        /// <summary>Records PrintFamilyStatisticsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
        {
            return Record(nameof(PrintFamilyStatisticsAsync), query);
        }

        /// <summary>Records ExportFamilyStatisticsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
        {
            return Record(nameof(ExportFamilyStatisticsAsync), query);
        }

        /// <summary>Records GetMinistryOptionsAsync.</summary>
        /// <param name="kind">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind)
        {
            return Record(nameof(GetMinistryOptionsAsync), kind);
        }

        /// <summary>Records GetMinistryMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query)
        {
            return Record(nameof(GetMinistryMembersAsync), query);
        }

        /// <summary>Records PrintMinistryMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintMinistryMembersAsync(MinistryMemberReportQueryDTO query)
        {
            return Record(nameof(PrintMinistryMembersAsync), query);
        }

        /// <summary>Records ExportMinistryMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportMinistryMembersAsync(MinistryMemberReportQueryDTO query)
        {
            return Record(nameof(ExportMinistryMembersAsync), query);
        }

        /// <summary>Records GetMinistriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistriesAsync(MinistryReportQueryDTO query)
        {
            return Record(nameof(GetMinistriesAsync), query);
        }

        /// <summary>Records PrintMinistriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintMinistriesAsync(MinistryReportQueryDTO query)
        {
            return Record(nameof(PrintMinistriesAsync), query);
        }

        /// <summary>Records ExportMinistriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportMinistriesAsync(MinistryReportQueryDTO query)
        {
            return Record(nameof(ExportMinistriesAsync), query);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            Arguments.Add(argument);
            return Task.FromResult(Answer);
        }
    }
}
