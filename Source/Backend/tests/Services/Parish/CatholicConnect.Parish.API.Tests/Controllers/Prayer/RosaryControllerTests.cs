namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="RosaryController"/>: protected by the token and the Prayer Wall feature (131), one read-only GET action that calls the service once and maps its status.
    /// </summary>
    public class RosaryControllerTests
    {
        private readonly FakeRosaryService _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and has no anonymous action.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature()
        {
            var controller = typeof(RosaryController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(RosaryController.GetRosary)));
        }

        /// <summary>The controller declares only GetRosary, a GET without parameters.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheGetAction()
        {
            string[] actions = [.. typeof(RosaryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(RosaryController.GetRosary)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RosaryController), nameof(RosaryController.GetRosary)));
            Assert.Empty(typeof(RosaryController).GetMethod(nameof(RosaryController.GetRosary))!.GetParameters());
        }

        /// <summary>The action calls the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRosary_CallsTheServiceAndReturns200()
        {
            var controller = new RosaryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetRosary();

            Assert.Equal([nameof(IRosaryService.GetRosaryAsync)], _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
