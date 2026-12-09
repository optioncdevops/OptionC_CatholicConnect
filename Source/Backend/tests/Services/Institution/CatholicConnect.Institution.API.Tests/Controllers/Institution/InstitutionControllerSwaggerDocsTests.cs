namespace CatholicConnect.Institution.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Checks that <see cref="InstitutionController"/> and every other controller of the Institution API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class InstitutionControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(InstitutionController).Assembly);

            Assert.Empty(problems);
        }
    }
}
