namespace CatholicConnect.Parish.API.Tests.Controllers.StoreOrderSetting
{
    /// <summary>
    /// Tests for <see cref="StoreOrderSettingController"/>: the class is protected by the token and the Store Settings feature (118) (Read for the GET, Read/Write for the POST, decided by
    /// the verb), no action overrides it or is anonymous, each action carries its verb and action name, the save takes a JSON body that carries no parish, user or audit value, each
    /// action calls its service method once with the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged.
    /// </summary>
    public class StoreOrderSettingControllerTests
    {
        private readonly FakeStoreOrderSettingService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [nameof(StoreOrderSettingController.GetOrderSettings), nameof(StoreOrderSettingController.SaveOrderSettings)];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreOrderSettingController Create()
        {
            return new StoreOrderSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Settings feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreSettingsFeature()
        {
            var controller = typeof(StoreOrderSettingController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreSettings, access.Feature);
            Assert.Equal(118, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreOrderSettingController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreOrderSettingController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreOrderSettingController), action)).Name);
        }

        /// <summary>The read carries the GET verb and the save the POST verb, and the save binds the JSON body.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBinding()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreOrderSettingController), nameof(StoreOrderSettingController.GetOrderSettings)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreOrderSettingController), nameof(StoreOrderSettingController.SaveOrderSettings)));
            Assert.Empty(typeof(StoreOrderSettingController).GetMethod(nameof(StoreOrderSettingController.GetOrderSettings))!.GetParameters());
            Assert.NotNull(typeof(StoreOrderSettingController).GetMethod(nameof(StoreOrderSettingController.SaveOrderSettings))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The settings form carries only its own columns: no parish, user or audit value.</summary>
        [Fact]
        public void Request_CarriesOnlyTheSettings()
        {
            Assert.Equal(
                new[]
                {
                    nameof(StoreOrderSettingDTO.OrderingEnabled), nameof(StoreOrderSettingDTO.ReservationHours), nameof(StoreOrderSettingDTO.MaxOpenOrdersPerMember),
                    nameof(StoreOrderSettingDTO.MaxLinesPerOrder), nameof(StoreOrderSettingDTO.PickupInstructions), nameof(StoreOrderSettingDTO.DeliveryEnabled), nameof(StoreOrderSettingDTO.AllowCashOnDelivery), nameof(StoreOrderSettingDTO.DeliveryNote)
                }.Order(),
                typeof(StoreOrderSettingDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Each action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var input = new StoreOrderSettingDTO { OrderingEnabled = true, ReservationHours = 48, MaxOpenOrdersPerMember = 5, MaxLinesPerOrder = 30 };

            await controller.GetOrderSettings();
            Assert.Null(_service.LastArgument);
            await controller.SaveOrderSettings(input);
            Assert.Same(input, _service.LastArgument);

            Assert.Equal([nameof(FakeStoreOrderSettingService.GetOrderSettingsAsync), nameof(FakeStoreOrderSettingService.SaveOrderSettingsAsync)], _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden)]
        public async Task Actions_MapTheStatusAndKeepTheEnvelope(int statusCode)
        {
            _service.Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." };
            var controller = Create();

            var read = await controller.GetOrderSettings();
            var saved = await controller.SaveOrderSettings(new StoreOrderSettingDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(read));
            Assert.Equal(statusCode, ActionResults.StatusOf(saved));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(saved).Value);
        }
    }
}
