namespace CatholicConnect.Diocese.API.Tests.Controllers.Diocese
{
    /// <summary>
    /// Checks that <see cref="DioceseController"/> and every other controller of the Diocese API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class DioceseControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(DioceseController).Assembly);

            Assert.Empty(problems);
        }
    }
}
