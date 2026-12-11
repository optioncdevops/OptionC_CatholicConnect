namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="TodayController"/>: protected by the token and the Prayer Wall feature (131), one GET action without parameters that calls the service once and maps its status.
    /// </summary>
    public class TodayControllerTests
    {
        private readonly FakePrayerDayServices _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and declares only GetToday as an authenticated GET.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresOnlyGetToday()
        {
            var controller = typeof(TodayController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(TodayController.GetToday)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(TodayController.GetToday)));
            Assert.Empty(controller.GetMethod(nameof(TodayController.GetToday))!.GetParameters());
        }

        /// <summary>The action calls the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetToday_CallsTheServiceAndReturns200()
        {
            var controller = new TodayController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetToday();

            Assert.Equal([nameof(ITodayService.GetTodayAsync)], _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
