namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqController"/>: the class needs the token and the AI FAQ staff right (feature 26), every action has the expected verb, action name and Swagger text, the controller offers no delete
    /// (an entry is retired), no input carries a user, an audit column, a status other than the status action's, the portal of an update or a knowledge version, and the service answers reach the client as their HTTP status.
    /// </summary>
    public class AIFaqControllerTests
    {
        private readonly FakeAIFaqService _service = new();

        private AIFaqController Controller()
        {
            return new AIFaqController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI FAQ page, the feature id is 26, and the Swagger group and tag are set.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheFaqRight()
        {
            Assert.NotNull(typeof(AIFaqController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Faq, typeof(AIFaqController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(26, (int)AIAssistantFeature.Faq);
            Assert.NotNull(typeof(AIFaqController).GetCustomAttribute<ApiExplorerSettingsAttribute>());
        }

        /// <summary>
        /// Each action has its HTTP verb, its action name (the constant of ApiActionName) and its Swagger summary and description; the controller has exactly these five public actions.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AIFaqController.GetAIFaqList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIFaqController.GetAIFaqById), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIFaqController.AddAIFaq), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIFaqController.UpdateAIFaq), typeof(HttpPutAttribute))]
        [InlineData(nameof(AIFaqController.UpdateAIFaqStatus), typeof(HttpPutAttribute))]
        public void Action_HasItsVerbItsNameAndItsSwaggerText(string action, Type verb)
        {
            var method = typeof(AIFaqController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            var operation = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(operation.Summary));
            Assert.False(string.IsNullOrWhiteSpace(operation.Description));
            Assert.Equal(5, typeof(AIFaqController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// The controller carries the Swagger tag text and the action names are the constants of the AIAssistant section of ApiActionName.
        /// </summary>
        [Fact]
        public void Swagger_TagAndActionNames_AreConstants()
        {
            Assert.False(string.IsNullOrWhiteSpace(typeof(AIFaqController).GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerTagAttribute>()!.Description));
            Assert.Equal("GetAIFaqList", ApiActionName.AIAssistant.GetAIFaqList);
            Assert.Equal("AddAIFaq", ApiActionName.AIAssistant.AddAIFaq);
            Assert.Equal("UpdateAIFaqStatus", ApiActionName.AIAssistant.UpdateAIFaqStatus);
        }

        /// <summary>
        /// The controller offers NO delete: no HTTP DELETE action and no public method named for a delete, a remove or a purge; an entry is retired with the status action.
        /// </summary>
        [Fact]
        public void Controller_OffersNoDeleteAction()
        {
            var methods = typeof(AIFaqController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.DoesNotContain(methods, method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
            Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Purge", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The server decides the rest: no input carries a user, an audit column, a knowledge version, hit counters or a key, and only the add names the portal (an update never changes it).
        /// </summary>
        [Fact]
        public void Inputs_HaveNoUserAuditKnowledgeVersionOrKeyColumn()
        {
            Type[] inputs = [typeof(AIFaqBaseDTO), typeof(AIFaqDTO), typeof(AIFaqUpdateDTO), typeof(AIFaqStatusDTO), typeof(AIFaqIdDTO), typeof(AIFaqQueryDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name).Where(name => name != nameof(PagedQueryDTO.SortBy))];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal) || name.EndsWith("At", StringComparison.Ordinal)
                || name.Contains("KnowledgeVersion", StringComparison.OrdinalIgnoreCase) || name.Contains("Hit", StringComparison.OrdinalIgnoreCase) || name.Contains("Key", StringComparison.OrdinalIgnoreCase));
            Assert.Contains("PortalCode", typeof(AIFaqDTO).GetProperties().Select(property => property.Name));
            Assert.DoesNotContain("PortalCode", typeof(AIFaqUpdateDTO).GetProperties().Select(property => property.Name));
            Assert.DoesNotContain("Status", typeof(AIFaqBaseDTO).GetProperties().Select(property => property.Name));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers from the service status (201 for the add).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var list = new AIFaqQueryDTO();
            var one = new AIFaqIdDTO();
            var add = new AIFaqDTO();
            var update = new AIFaqUpdateDTO();
            var status = new AIFaqStatusDTO();

            var reads = new List<IActionResult> { await Controller().GetAIFaqList(list), await Controller().GetAIFaqById(one) };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var created = await Controller().AddAIFaq(add);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var updated = await Controller().UpdateAIFaq(update);
            var switched = await Controller().UpdateAIFaqStatus(status);

            Assert.All(reads, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(switched));
            Assert.Equal(
                [nameof(IAIFaqService.GetAIFaqListAsync), nameof(IAIFaqService.GetAIFaqByIdAsync), nameof(IAIFaqService.AddAIFaqAsync), nameof(IAIFaqService.UpdateAIFaqAsync), nameof(IAIFaqService.UpdateAIFaqStatusAsync)],
                _service.Calls);
            Assert.Same(status, _service.LastArgument);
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

            var add = await Controller().AddAIFaq(new AIFaqDTO());
            var update = await Controller().UpdateAIFaq(new AIFaqUpdateDTO());
            var status = await Controller().UpdateAIFaqStatus(new AIFaqStatusDTO());
            var one = await Controller().GetAIFaqById(new AIFaqIdDTO());

            Assert.Equal(expected, ActionResults.StatusOf(add));
            Assert.Equal(expected, ActionResults.StatusOf(update));
            Assert.Equal(expected, ActionResults.StatusOf(status));
            Assert.Equal(expected, ActionResults.StatusOf(one));
        }
    }
}
