namespace CatholicConnect.Parish.API.Tests.Controllers.StoreSaleSetting
{
    /// <summary>
    /// Tests for <see cref="StoreSaleSettingController"/>: the class is protected by the token and the Store Settings feature (118, Admin only by default), no action overrides it or is
    /// anonymous, the read is a GET and the save a POST with a JSON body, no request carries a parish, a user or an audit value, each action calls its service method once and maps the
    /// status of the ResultArgs to the HTTP answer with the envelope unchanged.
    /// </summary>
    public class StoreSaleSettingControllerTests
    {
        private readonly FakeStoreSaleSettingService _service = new();

        /// <summary>Gets both actions of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [nameof(StoreSaleSettingController.GetSalesSettings), nameof(StoreSaleSettingController.SaveSalesSettings)];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreSaleSettingController Create()
        {
            return new StoreSaleSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Settings feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreSettingsFeature()
        {
            var controller = typeof(StoreSaleSettingController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreSettings, access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreSaleSettingController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreSaleSettingController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreSaleSettingController), action)).Name);
        }

        /// <summary>The controller declares exactly the two actions, the read as a GET and the save as a POST with a body.</summary>
        [Fact]
        public void Class_DeclaresTheTwoActionsWithTheirVerbs()
        {
            string[] actions = [.. typeof(StoreSaleSettingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(StoreSaleSettingController.GetSalesSettings), nameof(StoreSaleSettingController.SaveSalesSettings)], actions.Order());
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreSaleSettingController), nameof(StoreSaleSettingController.GetSalesSettings)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreSaleSettingController), nameof(StoreSaleSettingController.SaveSalesSettings)));
            Assert.Empty(typeof(StoreSaleSettingController).GetMethod(nameof(StoreSaleSettingController.GetSalesSettings))!.GetParameters());
            Assert.NotNull(typeof(StoreSaleSettingController).GetMethod(nameof(StoreSaleSettingController.SaveSalesSettings))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The settings form carries only the five settings: no parish, user, audit value or currency.</summary>
        [Fact]
        public void Form_CarriesOnlyTheFiveSettings()
        {
            string[] names = [.. typeof(StoreSalesSettingDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(
                [nameof(StoreSalesSettingDTO.ReceiptFooter), nameof(StoreSalesSettingDTO.ReceiptPrefix), nameof(StoreSalesSettingDTO.ReturnPeriodDays), nameof(StoreSalesSettingDTO.StaffMaxDiscountPercent), nameof(StoreSalesSettingDTO.TaxRate)],
                names.Order());
        }

        /// <summary>Each action calls its service method once and the save passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = new StoreSalesSettingDTO { TaxRate = 8.25m, ReceiptPrefix = "R" };

            await controller.GetSalesSettings();
            Assert.Null(_service.LastArgument);
            await controller.SaveSalesSettings(form);
            Assert.Same(form, _service.LastArgument);

            Assert.Equal([nameof(FakeStoreSaleSettingService.GetSalesSettingsAsync), nameof(FakeStoreSaleSettingService.SaveSalesSettingsAsync)], _service.Calls);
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

            var read = await controller.GetSalesSettings();
            var save = await controller.SaveSalesSettings(new StoreSalesSettingDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(read));
            Assert.Equal(statusCode, ActionResults.StatusOf(save));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(save).Value);
        }
    }
}
