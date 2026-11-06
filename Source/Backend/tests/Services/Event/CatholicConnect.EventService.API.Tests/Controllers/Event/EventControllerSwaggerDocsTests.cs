namespace CatholicConnect.Event.API.Tests.Controllers.Event
{
    /// <summary>
    /// Checks that <see cref="EventController"/> and every other controller of the Event API carry the Swagger text:
    /// a group name, a tag description, and a summary and description on each action.
    /// </summary>
    public sealed class EventControllerSwaggerDocsTests
    {
        [Fact]
        public void Controllers_EveryControllerAndActionHasSwaggerText()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(EventController).Assembly);

            Assert.Empty(problems);
        }
    }
}
