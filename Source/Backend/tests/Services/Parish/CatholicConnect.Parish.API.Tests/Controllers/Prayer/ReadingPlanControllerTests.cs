namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ReadingPlanController"/>: protected by the token and the Prayer Wall feature (131), a GET and a POST with their binding, no request carries a parish or a
    /// user, each action calls its service method once and maps the status to the HTTP answer.
    /// </summary>
    public class ReadingPlanControllerTests
    {
        private readonly FakeReadingPlanService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ReadingPlanController Create()
        {
            return new ReadingPlanController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature, and no action overrides it or is anonymous.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature()
        {
            var controller = typeof(ReadingPlanController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (string action in new[] { nameof(ReadingPlanController.GetReadingPlan), nameof(ReadingPlanController.CheckPlanItem) })
            {
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>The controller declares exactly two actions with their verbs and binding.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            string[] actions = [.. typeof(ReadingPlanController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(ReadingPlanController.CheckPlanItem), nameof(ReadingPlanController.GetReadingPlan)], actions.Order());
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ReadingPlanController), nameof(ReadingPlanController.GetReadingPlan)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ReadingPlanController), nameof(ReadingPlanController.CheckPlanItem)));
            Assert.Empty(typeof(ReadingPlanController).GetMethod(nameof(ReadingPlanController.GetReadingPlan))!.GetParameters());
            Assert.NotNull(typeof(ReadingPlanController).GetMethod(nameof(ReadingPlanController.CheckPlanItem))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The body carries no parish, user or audit value.</summary>
        [Fact]
        public void Request_DoesNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. typeof(ReadingPlanItemDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["Id", "Position"], names.Order());
        }

        /// <summary>Each action calls its service method once with the request value.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var body = new ReadingPlanItemDTO { Id = 3, Position = 2 };

            await controller.GetReadingPlan();
            Assert.Null(_service.LastArgument);
            await controller.CheckPlanItem(body);
            Assert.Same(body, _service.LastArgument);

            Assert.Equal([nameof(IReadingPlanService.GetPlanAsync), nameof(IReadingPlanService.CheckItemAsync)], _service.Calls);
        }

        /// <summary>The envelope status maps to the HTTP answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Create().GetReadingPlan()));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.ReadingPlanItemNotFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().CheckPlanItem(new ReadingPlanItemDTO())));
        }
    }
}
