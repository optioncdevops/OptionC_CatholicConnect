namespace CatholicConnect.Seminary.API.Tests.Controllers.Seminary
{
    /// <summary>
    /// Checks that <see cref="SeminaryController"/> and every other controller of the Seminary API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class SeminaryControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(SeminaryController).Assembly);

            Assert.Empty(problems);
        }
    }
}
