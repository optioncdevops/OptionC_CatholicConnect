namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamController"/>: protected by the token and the Prayer Wall feature (131), one GET action without parameters that calls the service once and maps its status.
    /// </summary>
    public class LivestreamControllerTests
    {
        private readonly FakeLivestreamServices _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and declares only GetLivestream as a GET.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresOnlyGetLivestream()
        {
            var controller = typeof(LivestreamController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(LivestreamController.GetLivestream)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(LivestreamController.GetLivestream)));
            Assert.Empty(controller.GetMethod(nameof(LivestreamController.GetLivestream))!.GetParameters());
        }

        /// <summary>The action calls the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetLivestream_CallsTheServiceAndReturns200()
        {
            var controller = new LivestreamController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetLivestream();

            Assert.Equal([nameof(ILivestreamService.GetLivestreamAsync)], _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
