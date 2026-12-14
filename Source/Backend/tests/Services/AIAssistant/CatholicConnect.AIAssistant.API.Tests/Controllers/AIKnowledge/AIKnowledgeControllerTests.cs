namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIKnowledge
{
    /// <summary>
    /// Tests for <see cref="AIKnowledgeController"/>: the class needs the token and the AI Knowledge staff right (feature 24), every action has the expected verb and action name (the GET actions read, the POST and
    /// PUT actions write, so the staff filter asks Read for the first and Read/Write for the others), calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// Publishing and editing take the user from the token only: no input of the controller has a user column.
    /// </summary>
    public class AIKnowledgeControllerTests
    {
        private readonly FakeAIKnowledgeService _service = new();

        private AIKnowledgeController Controller()
        {
            return new AIKnowledgeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Knowledge page.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheKnowledgeRight()
        {
            Assert.NotNull(typeof(AIKnowledgeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Knowledge, typeof(AIKnowledgeController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(24, (int)AIAssistantFeature.Knowledge);
        }

        /// <summary>
        /// Each action has its HTTP verb and its action name; the controller has no other public action.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgeVersionList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgePageList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgePageById), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgeDiff), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgePageChangedLines), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgeGlossaryList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgeFreshness), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.GetAIKnowledgeFreshnessList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AIKnowledgeController.CreateAIKnowledgeDraft), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIKnowledgeController.SaveAIKnowledgeTerm), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIKnowledgeController.PublishAIKnowledgeVersion), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIKnowledgeController.DiscardAIKnowledgeDraft), typeof(HttpPostAttribute))]
        [InlineData(nameof(AIKnowledgeController.UpdateAIKnowledgePage), typeof(HttpPutAttribute))]
        [InlineData(nameof(AIKnowledgeController.UpdateAIKnowledgeFieldSensitivity), typeof(HttpPutAttribute))]
        public void Action_HasItsVerbAndItsActionName(string action, Type verb)
        {
            var method = typeof(AIKnowledgeController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            Assert.Equal(14, typeof(AIKnowledgeController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// There is no delete action: a catalog version is never removed (a Draft is discarded, a Published one is archived by the next publish).
        /// </summary>
        [Fact]
        public void Controller_HasNoDeleteAction()
        {
            var methods = typeof(AIKnowledgeController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.DoesNotContain(methods, method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null || method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// No input of the controller carries the staff user: who creates, edits or publishes comes from the token.
        /// </summary>
        [Fact]
        public void Inputs_CarryNoUserColumn()
        {
            Type[] inputs = [typeof(AIKnowledgeDraftDTO), typeof(AIKnowledgeVersionIdDTO), typeof(AIKnowledgeTermDTO), typeof(AIKnowledgePageUpdateDTO), typeof(AIKnowledgeFieldSensitivityDTO)];
            string[] names = [.. inputs.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.EndsWith("By", StringComparison.Ordinal) || name.Contains("Publisher", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers 200 (201 for the two POST saves) from the service answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var version = new AIKnowledgeVersionQueryDTO();
            var pages = new AIKnowledgePageQueryDTO();
            var key = new AIKnowledgePageKeyDTO();
            var diff = new AIKnowledgeDiffQueryDTO();
            var glossary = new AIKnowledgeGlossaryQueryDTO();
            var freshness = new AIKnowledgeFreshnessQueryDTO();
            var draft = new AIKnowledgeDraftDTO();
            var term = new AIKnowledgeTermDTO();
            var id = new AIKnowledgeVersionIdDTO();
            var page = new AIKnowledgePageUpdateDTO();
            var field = new AIKnowledgeFieldSensitivityDTO();

            var answers = new List<IActionResult>
            {
                await Controller().GetAIKnowledgeVersionList(version),
                await Controller().GetAIKnowledgePageList(pages),
                await Controller().GetAIKnowledgePageById(key),
                await Controller().GetAIKnowledgeDiff(diff),
                await Controller().GetAIKnowledgePageChangedLines(key),
                await Controller().GetAIKnowledgeGlossaryList(glossary),
                await Controller().GetAIKnowledgeFreshness(),
                await Controller().GetAIKnowledgeFreshnessList(freshness)
            };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var created = new List<IActionResult> { await Controller().CreateAIKnowledgeDraft(draft), await Controller().SaveAIKnowledgeTerm(term) };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var changed = new List<IActionResult> { await Controller().PublishAIKnowledgeVersion(id), await Controller().DiscardAIKnowledgeDraft(id), await Controller().UpdateAIKnowledgePage(page), await Controller().UpdateAIKnowledgeFieldSensitivity(field) };

            Assert.All(created, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(changed, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal(14, _service.Calls.Count);
            Assert.Equal(
                [nameof(IAIKnowledgeService.GetAIKnowledgeVersionListAsync), nameof(IAIKnowledgeService.GetAIKnowledgePageListAsync), nameof(IAIKnowledgeService.GetAIKnowledgePageByIdAsync), nameof(IAIKnowledgeService.GetAIKnowledgeDiffAsync),
                 nameof(IAIKnowledgeService.GetAIKnowledgePageChangedLinesAsync), nameof(IAIKnowledgeService.GetAIKnowledgeGlossaryListAsync), nameof(IAIKnowledgeService.GetAIKnowledgeFreshnessAsync), nameof(IAIKnowledgeService.GetAIKnowledgeFreshnessListAsync), nameof(IAIKnowledgeService.CreateAIKnowledgeDraftAsync), nameof(IAIKnowledgeService.SaveAIKnowledgeTermAsync),
                 nameof(IAIKnowledgeService.PublishAIKnowledgeVersionAsync), nameof(IAIKnowledgeService.DiscardAIKnowledgeDraftAsync), nameof(IAIKnowledgeService.UpdateAIKnowledgePageAsync), nameof(IAIKnowledgeService.UpdateAIKnowledgeFieldSensitivityAsync)],
                _service.Calls);
            Assert.Equal(8, answers.Count);
            Assert.Same(field, _service.LastArgument);
        }

        /// <summary>
        /// The two freshness reads are GET actions (Read Only staff may read them), pass the bound query to the service unchanged, and map the service refusals to their HTTP status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task FreshnessActions_PassTheQueryAndMapTheStatus()
        {
            var query = new AIKnowledgeFreshnessQueryDTO { PortalCode = "diocese", Kind = AIKnowledgeFreshnessKind.Orphaned, SortBy = "Route" };

            var summary = await Controller().GetAIKnowledgeFreshness();
            var list = await Controller().GetAIKnowledgeFreshnessList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(summary));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(list));
            Assert.Same(query, _service.LastArgument);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = "refused" };
            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(await Controller().GetAIKnowledgeFreshness()));
            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(await Controller().GetAIKnowledgeFreshnessList(query)));
        }

        /// <summary>
        /// The publish refusals and the other service answers map to their HTTP status: 400 with the problems, 401, 404, 409, 500.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var publish = await Controller().PublishAIKnowledgeVersion(new AIKnowledgeVersionIdDTO());
            var edit = await Controller().UpdateAIKnowledgePage(new AIKnowledgePageUpdateDTO());
            var page = await Controller().GetAIKnowledgePageById(new AIKnowledgePageKeyDTO());

            Assert.Equal(expected, ActionResults.StatusOf(publish));
            Assert.Equal(expected, ActionResults.StatusOf(edit));
            Assert.Equal(expected, ActionResults.StatusOf(page));
        }
    }
}
