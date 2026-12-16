namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomerReport
{
    /// <summary>
    /// A fake IAICustomerReportService: it records each call and its argument and answers with <see cref="FakeServiceBase.Answer"/>.
    /// </summary>
    public sealed class FakeAICustomerReportService: FakeServiceBase, IAICustomerReportService
    {
        /// <summary>Records a report read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAICustomerReportAsync(AICustomerReportQueryDTO query)
        {
            return Record(nameof(GetAICustomerReportAsync), query);
        }
    }

    /// <summary>
    /// Tests for <see cref="AICustomerReportController"/>: the class needs the token and the AI Customer Report staff right (feature 30), the one action is a GET with its action name and Swagger text, the
    /// controller offers nothing that writes, no input carries a user or an audit column, and the service answers reach the client as their HTTP status.
    /// </summary>
    public class AICustomerReportControllerTests
    {
        private readonly FakeAICustomerReportService _service = new();

        private AICustomerReportController Controller()
        {
            return new AICustomerReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Customer Report page (feature 30).
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheCustomerReportRight()
        {
            Assert.NotNull(typeof(AICustomerReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.CustomerReport, typeof(AICustomerReportController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(30, (int)AIAssistantFeature.CustomerReport);
            Assert.NotNull(typeof(AICustomerReportController).GetCustomAttribute<ApiExplorerSettingsAttribute>());
            Assert.False(string.IsNullOrWhiteSpace(typeof(AICustomerReportController).GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerTagAttribute>()!.Description));
        }

        /// <summary>
        /// The action has its HTTP verb, its action name and its Swagger summary and description; it is the only public action and it is a read.
        /// </summary>
        [Fact]
        public void Action_HasItsVerbItsNameAndItsSwaggerText()
        {
            var methods = typeof(AICustomerReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            var method = Assert.Single(methods);

            Assert.Equal(nameof(AICustomerReportController.GetAICustomerReport), method.Name);
            Assert.Single(method.GetCustomAttributes(typeof(HttpGetAttribute)));
            Assert.Equal(ApiActionName.AIAssistant.GetAICustomerReport, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            var operation = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(operation.Summary));
            Assert.False(string.IsNullOrWhiteSpace(operation.Description));
            Assert.Null(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.Null(method.GetCustomAttribute<HttpPutAttribute>());
            Assert.Null(method.GetCustomAttribute<HttpDeleteAttribute>());
        }

        /// <summary>
        /// The server decides who asks: the input carries no user, no account of the caller and no audit column (the customer filters are the report's own filters).
        /// </summary>
        [Fact]
        public void Input_HasNoUserOrAuditColumn()
        {
            string[] names = [.. typeof(AICustomerReportQueryDTO).GetProperties().Select(property => property.Name).Where(name => name != nameof(PagedQueryDTO.SortBy))];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal) || name.Equals("AccountId", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The action calls its service method once with the bound argument and answers 200 from the service status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerReport_CallsTheServiceAndReturns200()
        {
            var query = new AICustomerReportQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 31), TenantType = 2 };

            var result = await Controller().GetAICustomerReport(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerReportService.GetAICustomerReportAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// The service answers map to their HTTP status: 400, 401, 403, 500.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetAICustomerReport_ServiceRefuses_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var result = await Controller().GetAICustomerReport(new AICustomerReportQueryDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
    }
}
