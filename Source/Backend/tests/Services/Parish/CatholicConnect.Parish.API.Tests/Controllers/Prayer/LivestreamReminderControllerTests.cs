namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamReminderController"/>: protected by the token and the Prayer Wall feature (131), two actions with their verbs and binding, each calls its service method once and the status maps to the HTTP answer.
    /// </summary>
    public class LivestreamReminderControllerTests
    {
        private readonly FakeGatheringServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private LivestreamReminderController Create()
        {
            return new LivestreamReminderController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature and declares exactly two actions.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresTwoActions()
        {
            var controller = typeof(LivestreamReminderController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(LivestreamReminderController.GetLivestreamReminder), nameof(LivestreamReminderController.SaveLivestreamReminder)], actions.Order());
        }

        /// <summary>Each action carries its verb and the save binds the body.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            var controller = typeof(LivestreamReminderController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(LivestreamReminderController.GetLivestreamReminder)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(LivestreamReminderController.SaveLivestreamReminder)));
            Assert.NotNull(controller.GetMethod(nameof(LivestreamReminderController.SaveLivestreamReminder))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>Every action passes its value to the service and a 404 maps to the HTTP answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues_AndMapsTheStatus()
        {
            var controller = Create();
            var input = new LivestreamReminderDTO { IsOn = true };

            await controller.GetLivestreamReminder();
            await controller.SaveLivestreamReminder(input);

            Assert.Same(input, _service.LastArgument);
            Assert.Equal([nameof(ILivestreamReminderService.GetLivestreamReminderAsync), nameof(ILivestreamReminderService.SaveLivestreamReminderAsync)], _service.Calls);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().GetLivestreamReminder()));
        }
    }
}
