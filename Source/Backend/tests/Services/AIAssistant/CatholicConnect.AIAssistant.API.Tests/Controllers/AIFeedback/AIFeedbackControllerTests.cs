namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIFeedback
{
    /// <summary>
    /// A fake IAIFeedbackService: it records each call and its argument and answers with <see cref="FakeServiceBase.Answer"/>.
    /// </summary>
    public sealed class FakeAIFeedbackService: FakeServiceBase, IAIFeedbackService
    {
        /// <summary>Records a summary read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query)
        {
            return Record(nameof(GetAIFeedbackSummaryAsync), query);
        }

        /// <summary>Records a ratings list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query)
        {
            return Record(nameof(GetAIFeedbackListAsync), query);
        }

        /// <summary>Records a question list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query)
        {
            return Record(nameof(GetAIFeedbackQuestionListAsync), query);
        }
    }

    /// <summary>
    /// Tests for <see cref="AIFeedbackController"/>: the class needs the token and the AI Feedback staff right (feature 31), the three actions are GETs with their action names and Swagger text, the controller
    /// offers nothing that writes, no input carries a user or an audit column, and the service answers reach the client as their HTTP status.
    /// </summary>
    public class AIFeedbackControllerTests
    {
        private readonly FakeAIFeedbackService _service = new();

        private AIFeedbackController Controller()
        {
            return new AIFeedbackController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Feedback page (feature 31).
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheFeedbackRight()
        {
            Assert.NotNull(typeof(AIFeedbackController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Feedback, typeof(AIFeedbackController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(31, (int)AIAssistantFeature.Feedback);
            Assert.NotNull(typeof(AIFeedbackController).GetCustomAttribute<ApiExplorerSettingsAttribute>());
            Assert.False(string.IsNullOrWhiteSpace(typeof(AIFeedbackController).GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerTagAttribute>()!.Description));
        }

        /// <summary>
        /// Each action is a GET with its action name and its Swagger summary and description; the controller has exactly these three public actions and none of them writes.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="actionName">The expected action name.</param>
        [Theory]
        [InlineData(nameof(AIFeedbackController.GetAIFeedbackSummary), ApiActionName.AIAssistant.GetAIFeedbackSummary)]
        [InlineData(nameof(AIFeedbackController.GetAIFeedbackList), ApiActionName.AIAssistant.GetAIFeedbackList)]
        [InlineData(nameof(AIFeedbackController.GetAIFeedbackQuestionList), ApiActionName.AIAssistant.GetAIFeedbackQuestionList)]
        public void Action_HasItsVerbItsNameAndItsSwaggerText(string action, string actionName)
        {
            var method = typeof(AIFeedbackController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(typeof(HttpGetAttribute)));
            Assert.Equal(actionName, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            Assert.Equal(action, actionName);
            var operation = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(operation.Summary));
            Assert.False(string.IsNullOrWhiteSpace(operation.Description));
            Assert.Equal(3, typeof(AIFeedbackController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
            Assert.Null(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.Null(method.GetCustomAttribute<HttpPutAttribute>());
            Assert.Null(method.GetCustomAttribute<HttpDeleteAttribute>());
        }

        /// <summary>
        /// The server decides who asks: no input carries a user, an account of the caller or an audit column.
        /// </summary>
        [Fact]
        public void Inputs_HaveNoUserOrAuditColumn()
        {
            Type[] inputs = [typeof(AIFeedbackSummaryQueryDTO), typeof(AIFeedbackListQueryDTO), typeof(AIFeedbackQuestionListQueryDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name).Where(name => name != nameof(PagedQueryDTO.SortBy))];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal) || name.Equals("AccountId", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers 200 from the service status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturn200()
        {
            var summary = new AIFeedbackSummaryQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 31) };
            var list = new AIFeedbackListQueryDTO { Rating = 2 };
            var questions = new AIFeedbackQuestionListQueryDTO { Status = 3 };

            var summary200 = await Controller().GetAIFeedbackSummary(summary);
            var list200 = await Controller().GetAIFeedbackList(list);
            var questions200 = await Controller().GetAIFeedbackQuestionList(questions);

            Assert.All((IActionResult[])[summary200, list200, questions200], result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IAIFeedbackService.GetAIFeedbackSummaryAsync), nameof(IAIFeedbackService.GetAIFeedbackListAsync), nameof(IAIFeedbackService.GetAIFeedbackQuestionListAsync)], _service.Calls);
            Assert.Same(questions, _service.LastArgument);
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
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var summary = await Controller().GetAIFeedbackSummary(new AIFeedbackSummaryQueryDTO());
            var list = await Controller().GetAIFeedbackList(new AIFeedbackListQueryDTO());
            var questions = await Controller().GetAIFeedbackQuestionList(new AIFeedbackQuestionListQueryDTO());

            Assert.Equal(expected, ActionResults.StatusOf(summary));
            Assert.Equal(expected, ActionResults.StatusOf(list));
            Assert.Equal(expected, ActionResults.StatusOf(questions));
        }
    }
}
