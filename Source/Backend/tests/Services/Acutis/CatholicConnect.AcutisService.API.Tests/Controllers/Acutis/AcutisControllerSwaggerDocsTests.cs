namespace CatholicConnect.Acutis.API.Tests.Controllers.Acutis
{
    /// <summary>
    /// Checks that <see cref="AcutisController"/> and every other controller of the Acutis API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class AcutisControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(AcutisController).Assembly);

            Assert.Empty(problems);
        }
    }
}
