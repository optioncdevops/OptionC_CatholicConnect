namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIQuestion
{
    /// <summary>
    /// Tests for <see cref="AIQuestionController"/>: the class needs the token and the AI FAQ staff right (feature 26), every action has the expected verb, action name and Swagger text, the controller offers no
    /// delete (a question is dismissed), no input carries a user, an organization or a sample, and the service answers reach the client as their HTTP status.
    /// </summary>
    public class AIQuestionControllerTests
    {
        private readonly FakeAIQuestionService _service = new();

        private AIQuestionController Controller()
        {
            return new AIQuestionController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI FAQ page (feature 26).
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheFaqRight()
        {
            Assert.NotNull(typeof(AIQuestionController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Faq, typeof(AIQuestionController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.NotNull(typeof(AIQuestionController).GetCustomAttribute<ApiExplorerSettingsAttribute>());
            Assert.False(string.IsNullOrWhiteSpace(typeof(AIQuestionController).GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerTagAttribute>()!.Description));
        }

        /// <summary>
        /// Each action has its HTTP verb, its action name and its Swagger summary and description; the controller has exactly these four public actions.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AIQuestionController.GetAIQuestionList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIQuestionController.GetAIQuestionById), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIQuestionController.PromoteAIQuestion), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIQuestionController.DismissAIQuestion), typeof(HttpPutAttribute))]
        public void Action_HasItsVerbItsNameAndItsSwaggerText(string action, Type verb)
        {
            var method = typeof(AIQuestionController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            var operation = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(operation.Summary));
            Assert.False(string.IsNullOrWhiteSpace(operation.Description));
            Assert.Equal(4, typeof(AIQuestionController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// The controller offers NO delete: no HTTP DELETE action and no public method named for a delete, a remove or a purge; a question is hidden with the dismiss action.
        /// </summary>
        [Fact]
        public void Controller_OffersNoDeleteAction()
        {
            var methods = typeof(AIQuestionController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.DoesNotContain(methods, method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
            Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Purge", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The statistics are tenant-agnostic and the server decides the rest: no input carries a user, an account, an organization, a sample or an audit column.
        /// </summary>
        [Fact]
        public void Inputs_HaveNoUserOrganizationSampleOrAuditColumn()
        {
            Type[] inputs = [typeof(AIQuestionQueryDTO), typeof(AIQuestionIdDTO), typeof(AIQuestionDismissDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name).Where(name => name != nameof(PagedQueryDTO.SortBy))];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.Contains("Account", StringComparison.OrdinalIgnoreCase) || name.Contains("Diocese", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Parish", StringComparison.OrdinalIgnoreCase) || name.Contains("Tenant", StringComparison.OrdinalIgnoreCase) || name.Contains("Sample", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers from the service status (201 for the promote).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var list = new AIQuestionQueryDTO();
            var one = new AIQuestionIdDTO();
            var dismiss = new AIQuestionDismissDTO();

            var reads = new List<IActionResult> { await Controller().GetAIQuestionList(list), await Controller().GetAIQuestionById(one) };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var promoted = await Controller().PromoteAIQuestion(one);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var dismissed = await Controller().DismissAIQuestion(dismiss);

            Assert.All(reads, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(promoted));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(dismissed));
            Assert.Equal(
                [nameof(IAIQuestionService.GetAIQuestionListAsync), nameof(IAIQuestionService.GetAIQuestionByIdAsync), nameof(IAIQuestionService.PromoteAIQuestionAsync), nameof(IAIQuestionService.DismissAIQuestionAsync)],
                _service.Calls);
            Assert.Same(dismiss, _service.LastArgument);
            Assert.True(dismiss.IsDismissed);
        }

        /// <summary>
        /// The service answers map to their HTTP status: 400, 401, 403, 404, 409, 422, 500.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var promote = await Controller().PromoteAIQuestion(new AIQuestionIdDTO());
            var dismiss = await Controller().DismissAIQuestion(new AIQuestionDismissDTO());
            var one = await Controller().GetAIQuestionById(new AIQuestionIdDTO());

            Assert.Equal(expected, ActionResults.StatusOf(promote));
            Assert.Equal(expected, ActionResults.StatusOf(dismiss));
            Assert.Equal(expected, ActionResults.StatusOf(one));
        }
    }
}
