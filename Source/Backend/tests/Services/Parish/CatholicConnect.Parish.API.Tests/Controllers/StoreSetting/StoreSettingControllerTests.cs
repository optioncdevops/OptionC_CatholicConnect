namespace CatholicConnect.Parish.API.Tests.Controllers.StoreSetting
{
    /// <summary>
    /// Tests for <see cref="StoreSettingController"/>: the class is protected by the token and the Store Settings feature (118, its own right, not the Virtual Store page's),
    /// no action overrides it or is anonymous, the read is a GET and the save a POST with a JSON body, no request carries a parish, a user or an audit value, each action
    /// calls its service method once with the request values, and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged.
    /// </summary>
    public class StoreSettingControllerTests
    {
        private readonly FakeStoreSettingService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreSettingController Create()
        {
            return new StoreSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Settings feature, whose rights are the Admin's by default.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreSettingsFeature()
        {
            var controller = typeof(StoreSettingController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreSettings, access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
            Assert.Equal(118, (int)ParishFeature.StoreSettings);
            Assert.NotEqual(ParishFeature.VirtualStore, access.Feature);
        }

        /// <summary>The controller declares exactly the two actions with their names, verbs and bindings, and none is anonymous.</summary>
        [Fact]
        public void Class_DeclaresTheTwoActions()
        {
            var controller = typeof(StoreSettingController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(StoreSettingController.GetStoreSetting), nameof(StoreSettingController.SaveStoreSetting)], actions.Order());
            Assert.Equal(nameof(StoreSettingController.GetStoreSetting), Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, nameof(StoreSettingController.GetStoreSetting))).Name);
            Assert.Equal(nameof(StoreSettingController.SaveStoreSetting), Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, nameof(StoreSettingController.SaveStoreSetting))).Name);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(StoreSettingController.GetStoreSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(StoreSettingController.SaveStoreSetting)));
            Assert.Empty(controller.GetMethod(nameof(StoreSettingController.GetStoreSetting))!.GetParameters());
            Assert.NotNull(controller.GetMethod(nameof(StoreSettingController.SaveStoreSetting))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.All(actions, action => Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action)));
            Assert.All(actions, action => Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action)));
        }

        /// <summary>The settings request carries no parish, user or audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(StoreSettingDTO).GetProperties().Concat(typeof(StoreHourDTO).GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("UpdatedAt", names);
        }

        /// <summary>Both actions pass the request values to their service methods.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = new StoreSettingDTO { StoreName = "Parish Store", IsEnabled = true };

            await controller.GetStoreSetting();
            Assert.Null(_service.LastArgument);
            await controller.SaveStoreSetting(form);
            Assert.Same(form, _service.LastArgument);

            Assert.Equal([nameof(IStoreSettingService.GetStoreSettingAsync), nameof(IStoreSettingService.SaveStoreSettingAsync)], _service.Calls);
        }

        /// <summary>Both actions map the service status to the HTTP answer and return the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetStoreSetting(), await controller.SaveStoreSetting(new StoreSettingDTO { StoreName = "Parish Store" })];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
