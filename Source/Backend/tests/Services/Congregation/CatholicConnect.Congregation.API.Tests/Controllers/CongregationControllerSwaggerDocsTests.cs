namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// Checks that every controller of the Congregation API carries the Swagger text: a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class CongregationControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(AuthenticationController).Assembly);

            Assert.Empty(problems);
        }
    }
}
