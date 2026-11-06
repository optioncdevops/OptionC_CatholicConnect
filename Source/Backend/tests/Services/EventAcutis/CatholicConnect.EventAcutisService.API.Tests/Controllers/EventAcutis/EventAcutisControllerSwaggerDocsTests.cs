namespace CatholicConnect.EventAcutis.API.Tests.Controllers.EventAcutis
{
    /// <summary>
    /// Checks that <see cref="EventAcutisController"/> and every other controller of the EventAcutis API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class EventAcutisControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(EventAcutisController).Assembly);

            Assert.Empty(problems);
        }
    }
}
