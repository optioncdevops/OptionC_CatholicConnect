namespace CatholicConnect.Parish.API.Tests.Controllers.Parish
{
    /// <summary>
    /// Checks that <see cref="ParishController"/> and every other controller of the Parish API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class ParishControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(ParishController).Assembly);

            Assert.Empty(problems);
        }
    }
}
