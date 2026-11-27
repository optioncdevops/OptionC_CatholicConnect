namespace CatholicConnect.Report.API.Tests.Controllers.Report
{
    /// <summary>
    /// Checks that <see cref="ReportController"/> and every other controller of the Report API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class ReportControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(ReportController).Assembly);

            Assert.Empty(problems);
        }
    }
}
