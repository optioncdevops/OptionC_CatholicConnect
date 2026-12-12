namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIUsage
{
    /// <summary>
    /// Tests for <see cref="AIUsageController"/>: the class needs the token and the AI Usage staff right (feature 21), both actions only read (HTTP GET), call their service method once with the bound
    /// argument and map the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class AIUsageControllerTests
    {
        private readonly FakeAIUsageService _service = new();

        private AIUsageController Controller()
        {
            return new AIUsageController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Usage page.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheUsageRight()
        {
            Assert.NotNull(typeof(AIUsageController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Usage, typeof(AIUsageController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
        }

        /// <summary>
        /// Both actions are HTTP GET with their action names, and the controller has no other public action (nothing here writes).
        /// </summary>
        [Fact]
        public void Actions_AreGetOnlyWithTheExpectedNames()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIUsageController), nameof(AIUsageController.GetAIUsageList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIUsageController), nameof(AIUsageController.GetAIUsageSummary)));
            Assert.Equal("GetAIUsageList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIUsageController), nameof(AIUsageController.GetAIUsageList))[0].Name);
            Assert.Equal("GetAIUsageSummary", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIUsageController), nameof(AIUsageController.GetAIUsageSummary))[0].Name);
            Assert.Equal(2, typeof(AIUsageController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// A usage row and a summary row have no property that could carry chat text.
        /// </summary>
        [Fact]
        public void Results_HaveNoChatTextColumn()
        {
            string[] names = [.. typeof(AIUsageResult).GetProperties().Concat(typeof(AIUsageSummaryResult).GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Message", StringComparison.OrdinalIgnoreCase) || name.Contains("Prompt", StringComparison.OrdinalIgnoreCase) || name.Contains("Content", StringComparison.OrdinalIgnoreCase) || name.Contains("Text", StringComparison.OrdinalIgnoreCase) || name.Contains("Title", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Both actions call their service method once with the bound argument and answer 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnOk()
        {
            var list = new AIUsageQueryDTO();
            var summary = new AIUsageSummaryQueryDTO();

            var listResult = await Controller().GetAIUsageList(list);
            Assert.Same(list, _service.LastArgument);
            var summaryResult = await Controller().GetAIUsageSummary(summary);
            Assert.Same(summary, _service.LastArgument);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(listResult));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(summaryResult));
            Assert.Equal([nameof(IAIUsageService.GetAIUsageListAsync), nameof(IAIUsageService.GetAIUsageSummaryAsync)], _service.Calls);
        }

        /// <summary>
        /// The refusals of the service map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceRefuses_MapTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var list = await Controller().GetAIUsageList(new AIUsageQueryDTO());
            var summary = await Controller().GetAIUsageSummary(new AIUsageSummaryQueryDTO());

            Assert.Equal(expected, ActionResults.StatusOf(list));
            Assert.Equal(expected, ActionResults.StatusOf(summary));
        }
    }
}
