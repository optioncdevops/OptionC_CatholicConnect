namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ReadingController"/>: protected by the token and the Prayer Wall feature (131), one read-only GET action that calls the service once and maps its status.
    /// </summary>
    public class ReadingControllerTests
    {
        private readonly FakeReadingService _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and has no anonymous action.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature()
        {
            var controller = typeof(ReadingController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(ReadingController.GetTodayReadings)));
        }

        /// <summary>The controller declares GetTodayReadings (no parameters) and GetReadings (the date query), both GET.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheGetActions()
        {
            string[] actions = [.. typeof(ReadingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name).Order(StringComparer.Ordinal)];

            Assert.Equal([nameof(ReadingController.GetReadings), nameof(ReadingController.GetTodayReadings)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReadingController), nameof(ReadingController.GetTodayReadings)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReadingController), nameof(ReadingController.GetReadings)));
            Assert.Empty(typeof(ReadingController).GetMethod(nameof(ReadingController.GetTodayReadings))!.GetParameters());
            Assert.Equal(typeof(ReadingQueryDTO), Assert.Single(typeof(ReadingController).GetMethod(nameof(ReadingController.GetReadings))!.GetParameters()).ParameterType);
        }

        /// <summary>GetReadings passes the query to the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetReadings_CallsTheServiceWithTheQueryAndReturns200()
        {
            var controller = new ReadingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var query = new ReadingQueryDTO { Date = "2026-12-11" };

            var result = await controller.GetReadings(query);

            Assert.Equal([nameof(IReadingService.GetByDateAsync)], _service.Calls);
            Assert.Same(query, _service.LastQuery);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The action calls the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTodayReadings_CallsTheServiceAndReturns200()
        {
            var controller = new ReadingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetTodayReadings();

            Assert.Equal([nameof(IReadingService.GetTodayAsync)], _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
