namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AISecurity
{
    /// <summary>
    /// A fake IAISecurityService: it records each call and its argument and answers with <see cref="FakeServiceBase.Answer"/>.
    /// </summary>
    public sealed class FakeAISecurityService: FakeServiceBase, IAISecurityService
    {
        /// <summary>Records a list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAISecurityEventListAsync(AISecurityEventQueryDTO query)
        {
            return Record(nameof(GetAISecurityEventListAsync), query);
        }

        /// <summary>Records a summary read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query)
        {
            return Record(nameof(GetAISecuritySummaryAsync), query);
        }

        /// <summary>Records a review.</summary>
        /// <param name="input">The event and the state.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReviewAISecurityEventAsync(AISecurityReviewDTO input)
        {
            return Record(nameof(ReviewAISecurityEventAsync), input);
        }
    }

    /// <summary>
    /// Tests for <see cref="AISecurityController"/>: the class needs the token and the AI Security staff right (feature 29), every action has the expected verb, action name and Swagger text, the controller offers
    /// no delete (a blocked request is reviewed, never deleted), no input carries a user or an audit column, and the service answers reach the client as their HTTP status.
    /// </summary>
    public class AISecurityControllerTests
    {
        private readonly FakeAISecurityService _service = new();

        private AISecurityController Controller()
        {
            return new AISecurityController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Security page (feature 29).
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheSecurityRight()
        {
            Assert.NotNull(typeof(AISecurityController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Security, typeof(AISecurityController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(29, (int)AIAssistantFeature.Security);
            Assert.NotNull(typeof(AISecurityController).GetCustomAttribute<ApiExplorerSettingsAttribute>());
            Assert.False(string.IsNullOrWhiteSpace(typeof(AISecurityController).GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerTagAttribute>()!.Description));
        }

        /// <summary>
        /// Each action has its HTTP verb, its action name and its Swagger summary and description; the controller has exactly these three public actions.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AISecurityController.GetAISecurityEventList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AISecurityController.GetAISecuritySummary), typeof(HttpGetAttribute))]
        [InlineData(nameof(AISecurityController.ReviewAISecurityEvent), typeof(HttpPutAttribute))]
        public void Action_HasItsVerbItsNameAndItsSwaggerText(string action, Type verb)
        {
            var method = typeof(AISecurityController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            var operation = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(operation.Summary));
            Assert.False(string.IsNullOrWhiteSpace(operation.Description));
            Assert.Equal(3, typeof(AISecurityController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// The controller offers NO delete: no HTTP DELETE action and no public method named for a delete, a remove or a purge.
        /// </summary>
        [Fact]
        public void Controller_OffersNoDeleteAction()
        {
            var methods = typeof(AISecurityController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.DoesNotContain(methods, method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
            Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Purge", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The server decides who reviews: no input carries a user, an account, an organization or an audit column.
        /// </summary>
        [Fact]
        public void Inputs_HaveNoUserOrAuditColumn()
        {
            Type[] inputs = [typeof(AISecurityEventQueryDTO), typeof(AISecuritySummaryQueryDTO), typeof(AISecurityReviewDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name).Where(name => name != nameof(PagedQueryDTO.SortBy))];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.Contains("Account", StringComparison.OrdinalIgnoreCase) || name.Contains("Diocese", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Parish", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal) || name.EndsWith("At", StringComparison.Ordinal));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers from the service status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var list = new AISecurityEventQueryDTO();
            var summary = new AISecuritySummaryQueryDTO();
            var review = new AISecurityReviewDTO { Id = 3 };

            var list200 = await Controller().GetAISecurityEventList(list);
            var summary200 = await Controller().GetAISecuritySummary(summary);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var review200 = await Controller().ReviewAISecurityEvent(review);

            Assert.All((IActionResult[])[list200, summary200, review200], result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IAISecurityService.GetAISecurityEventListAsync), nameof(IAISecurityService.GetAISecuritySummaryAsync), nameof(IAISecurityService.ReviewAISecurityEventAsync)], _service.Calls);
            Assert.Same(review, _service.LastArgument);
        }

        /// <summary>
        /// The service answers map to their HTTP status: 400, 401, 403, 404, 500.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var review = await Controller().ReviewAISecurityEvent(new AISecurityReviewDTO());
            var list = await Controller().GetAISecurityEventList(new AISecurityEventQueryDTO());
            var summary = await Controller().GetAISecuritySummary(new AISecuritySummaryQueryDTO());

            Assert.Equal(expected, ActionResults.StatusOf(review));
            Assert.Equal(expected, ActionResults.StatusOf(list));
            Assert.Equal(expected, ActionResults.StatusOf(summary));
        }
    }
}
