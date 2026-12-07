namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIAssistant
{
    /// <summary>
    /// Checks that <see cref="AIAssistantController"/> and every other controller of the AIAssistant API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class AIAssistantControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(AIAssistantController).Assembly);

            Assert.Empty(problems);
        }
    }
}
