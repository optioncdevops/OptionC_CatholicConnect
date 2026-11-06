namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.ParishAcutis
{
    /// <summary>
    /// Checks that <see cref="ParishAcutisController"/> and every other controller of the ParishAcutis API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class ParishAcutisControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(ParishAcutisController).Assembly);

            Assert.Empty(problems);
        }
    }
}
