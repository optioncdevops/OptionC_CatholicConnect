namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIRule
{
    /// <summary>
    /// Tests for <see cref="AIRuleController"/>: the class needs the token and the AI Rules staff right (feature 25), every action has the expected verb and name, and the locked baseline can never be deleted or
    /// changed through the API: the controller offers NO delete action (no HTTP DELETE, no method named for a delete or a removal), the only write actions are the add (POST) and the two PUT changes whose
    /// service answers 403 for a locked rule, and no input carries a locked flag, a user or a customer (Phase 1 has global rules only).
    /// </summary>
    public class AIRuleControllerTests
    {
        private readonly FakeAIRuleService _service = new();

        private AIRuleController Controller()
        {
            return new AIRuleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Rules page.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheRulesRight()
        {
            Assert.NotNull(typeof(AIRuleController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Rules, typeof(AIRuleController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(25, (int)AIAssistantFeature.Rules);
        }

        /// <summary>
        /// Each action has its HTTP verb and its action name; the controller has exactly these seven public actions.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AIRuleController.GetAIRuleList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIRuleController.GetAIRuleById), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIRuleController.GetAIRuleHistoryList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIRuleController.GetAIRulesPack), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIRuleController.SaveAIRule), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIRuleController.UpdateAIRule), typeof(HttpPutAttribute))]
        [InlineData(nameof(AIRuleController.UpdateAIRuleStatus), typeof(HttpPutAttribute))]
        public void Action_HasItsVerbAndItsActionName(string action, Type verb)
        {
            var method = typeof(AIRuleController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            Assert.Equal(7, typeof(AIRuleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// The controller offers NO delete: no HTTP DELETE action and no public method named for a delete, a remove or a purge. A locked rule can never be deleted, and a staff rule is switched off instead.
        /// </summary>
        [Fact]
        public void Controller_OffersNoDeleteAction()
        {
            var methods = typeof(AIRuleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.DoesNotContain(methods, method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
            Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Purge", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(typeof(IAIRuleService).GetMethods(), method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The write actions are exactly the add, the update and the status change: the only ways a rule changes, and the last two are the ones a locked rule is refused on (403 from the service).
        /// </summary>
        [Fact]
        public void WriteActions_AreOnlyAddUpdateAndStatus()
        {
            string[] writes = [.. typeof(AIRuleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttribute<HttpGetAttribute>() is null).Select(method => method.Name).Order()];

            Assert.Equal([nameof(AIRuleController.SaveAIRule), nameof(AIRuleController.UpdateAIRule), nameof(AIRuleController.UpdateAIRuleStatus)], writes);
        }

        /// <summary>
        /// Every write path to a locked row is refused: the 403 the service answers for a locked rule reaches the client as 403 from the update and from the status change, and a rule the add creates is not locked
        /// because the add input has no locked flag.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task LockedRule_UpdateAndStatus_AreRefusedWith403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = AIRuleMessages.RuleLocked };

            var update = await Controller().UpdateAIRule(new AIRuleUpdateDTO { Id = 1 });
            var status = await Controller().UpdateAIRuleStatus(new AIRuleStatusDTO { Id = 1, IsActive = false });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(update));
            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(status));
            Assert.Equal("This rule is locked and cannot be changed.", ((ResultArgs)((ObjectResult)update).Value!).StatusMessage);
        }

        /// <summary>
        /// Phase 1 has global rules only and the server decides the rest: no input carries a customer (account, diocese, parish, tenant), a user or a locked flag.
        /// </summary>
        [Fact]
        public void Inputs_HaveNoCustomerUserOrLockedColumn()
        {
            Type[] inputs = [typeof(AIRuleBaseDTO), typeof(AIRuleDTO), typeof(AIRuleUpdateDTO), typeof(AIRuleStatusDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Account", StringComparison.OrdinalIgnoreCase) || name.Contains("Diocese", StringComparison.OrdinalIgnoreCase) || name.Contains("Parish", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Tenant", StringComparison.OrdinalIgnoreCase) || name.Contains("Customer", StringComparison.OrdinalIgnoreCase) || name.Contains("User", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Locked", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal));
            Assert.Contains("PortalScope", names);
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers from the service status (201 for the add).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var list = new AIRuleQueryDTO();
            var one = new AIRuleIdDTO();
            var history = new AIRuleHistoryQueryDTO();
            var pack = new AIRulesPackQueryDTO();
            var add = new AIRuleDTO();
            var update = new AIRuleUpdateDTO();
            var status = new AIRuleStatusDTO();

            var reads = new List<IActionResult> { await Controller().GetAIRuleList(list), await Controller().GetAIRuleById(one), await Controller().GetAIRuleHistoryList(history), await Controller().GetAIRulesPack(pack) };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var created = await Controller().SaveAIRule(add);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var updated = await Controller().UpdateAIRule(update);
            var switched = await Controller().UpdateAIRuleStatus(status);

            Assert.All(reads, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(switched));
            Assert.Equal(
                [nameof(IAIRuleService.GetAIRuleListAsync), nameof(IAIRuleService.GetAIRuleByIdAsync), nameof(IAIRuleService.GetAIRuleHistoryListAsync), nameof(IAIRuleService.GetAIRulesPackAsync),
                 nameof(IAIRuleService.SaveAIRuleAsync), nameof(IAIRuleService.UpdateAIRuleAsync), nameof(IAIRuleService.UpdateAIRuleStatusAsync)],
                _service.Calls);
            Assert.Same(status, _service.LastArgument);
        }

        /// <summary>
        /// The service answers map to their HTTP status: 400, 401, 403, 404, 409, 500.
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
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var add = await Controller().SaveAIRule(new AIRuleDTO());
            var update = await Controller().UpdateAIRule(new AIRuleUpdateDTO());
            var one = await Controller().GetAIRuleById(new AIRuleIdDTO());

            Assert.Equal(expected, ActionResults.StatusOf(add));
            Assert.Equal(expected, ActionResults.StatusOf(update));
            Assert.Equal(expected, ActionResults.StatusOf(one));
        }
    }
}
