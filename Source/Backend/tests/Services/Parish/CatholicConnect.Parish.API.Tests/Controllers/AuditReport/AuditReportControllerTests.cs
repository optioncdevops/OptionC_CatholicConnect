namespace CatholicConnect.Parish.API.Tests.Controllers.AuditReport
{
    /// <summary>
    /// Tests for <see cref="AuditReportController"/>: the class is protected by the token and the Audit Report feature (88), the one action reads the query
    /// string, carries no parish, calls its service method once with the query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class AuditReportControllerTests
    {
        private readonly FakeAuditReportService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private AuditReportController Create()
        {
            return new AuditReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Audit Report feature; the one action is a GET from the query string and not anonymous.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheAuditReportFeature()
        {
            var controller = typeof(AuditReportController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.AuditReport, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(88, (int)ParishFeature.AuditReport);
            Assert.Equal([nameof(AuditReportController.GetAuditReport)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(AuditReportController.GetAuditReport)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, nameof(AuditReportController.GetAuditReport)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(AuditReportController.GetAuditReport)));
            Assert.NotNull(controller.GetMethod(nameof(AuditReportController.GetAuditReport))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.DoesNotContain("ParishId", typeof(AuditReportQueryDTO).GetProperties().Select(property => property.Name));
        }

        /// <summary>The action passes the query to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAuditReport_PassesTheQuery()
        {
            var query = new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024, Category = AuditReportCategory.Baptisms };

            await Create().GetAuditReport(query);

            Assert.Same(query, _service.LastArgument);
            Assert.Equal([nameof(IAuditReportService.GetYearlyAsync)], _service.Calls);
        }

        /// <summary>The action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetAuditReport_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetAuditReport(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024 });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }

    /// <summary>
    /// Hand-written fake of IAuditReportService: answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeAuditReportService: IAuditReportService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetYearlyAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetYearlyAsync(AuditReportQueryDTO query)
        {
            Calls.Add(nameof(GetYearlyAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }
    }
}
