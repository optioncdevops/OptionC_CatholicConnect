namespace CatholicConnect.JobPortal.API.Tests.Controllers.JobPortal
{
    /// <summary>
    /// Checks that <see cref="JobPortalController"/> and every other controller of the JobPortal API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class JobPortalControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(JobPortalController).Assembly);

            Assert.Empty(problems);
        }
    }
}
