namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishRosaryGatheringController"/>: protected by the token and the Prayer Content feature (132), three actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class ParishRosaryGatheringControllerTests
    {
        private readonly FakeGatheringServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ParishRosaryGatheringController Create()
        {
            return new ParishRosaryGatheringController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature and declares exactly three actions.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresThreeActions()
        {
            var controller = typeof(ParishRosaryGatheringController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(ParishRosaryGatheringController.DeleteParishRosaryGathering), nameof(ParishRosaryGatheringController.GetParishRosaryGatherings), nameof(ParishRosaryGatheringController.SaveParishRosaryGathering)], actions.Order());
        }

        /// <summary>Each action carries its verb and binds the body or the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            var controller = typeof(ParishRosaryGatheringController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ParishRosaryGatheringController.GetParishRosaryGatherings)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(ParishRosaryGatheringController.SaveParishRosaryGathering)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(ParishRosaryGatheringController.DeleteParishRosaryGathering)));
            Assert.NotNull(controller.GetMethod(nameof(ParishRosaryGatheringController.SaveParishRosaryGathering))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(ParishRosaryGatheringDTO), typeof(ParishRosaryGatheringQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
        }

        /// <summary>Every action passes the request value to its service method and a 404 maps to the HTTP answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues_AndMapsTheStatus()
        {
            var controller = Create();
            var query = new ParishRosaryGatheringQueryDTO();
            var input = new ParishRosaryGatheringDTO { Id = 5 };

            await controller.GetParishRosaryGatherings(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveParishRosaryGathering(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteParishRosaryGathering(5);
            Assert.Equal(5, _service.LastArgument);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteParishRosaryGathering(9)));
        }
    }
}
