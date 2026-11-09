namespace CatholicConnect.Donor.API.Tests.Controllers.Donor
{
    /// <summary>
    /// Checks that <see cref="DonorController"/> and every other controller of the Donor API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class DonorControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(DonorController).Assembly);

            Assert.Empty(problems);
        }
    }
}
