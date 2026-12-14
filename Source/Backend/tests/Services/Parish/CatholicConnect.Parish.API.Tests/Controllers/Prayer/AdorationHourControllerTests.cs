namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="AdorationHourController"/>: protected by the token and the Prayer Content feature (132), three actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class AdorationHourControllerTests
    {
        private readonly FakePrayerContentServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private AdorationHourController Create()
        {
            return new AdorationHourController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature, declares exactly three actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresThreeActions()
        {
            var controller = typeof(AdorationHourController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(AdorationHourController.DeleteAdorationHour), nameof(AdorationHourController.GetAdorationHours), nameof(AdorationHourController.SaveAdorationHour)], actions.Order());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>Each action carries its verb and binds the body or the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            var controller = typeof(AdorationHourController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(AdorationHourController.GetAdorationHours)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(AdorationHourController.SaveAdorationHour)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(AdorationHourController.DeleteAdorationHour)));
            Assert.NotNull(controller.GetMethod(nameof(AdorationHourController.GetAdorationHours))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(AdorationHourController.SaveAdorationHour))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(AdorationHourController.DeleteAdorationHour))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(AdorationHourDTO), typeof(AdorationHourQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new AdorationHourQueryDTO();
            var input = new AdorationHourDTO { Id = 5 };

            await controller.GetAdorationHours(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveAdorationHour(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteAdorationHour(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(IAdorationHourService.GetAdorationHoursAsync), nameof(IAdorationHourService.SaveAdorationHourAsync), nameof(IAdorationHourService.DeleteAdorationHourAsync)], _service.Calls);
        }

        /// <summary>The save maps 201 and 409, and the delete maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SaveAdorationHour(new AdorationHourDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Exist };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SaveAdorationHour(new AdorationHourDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteAdorationHour(9)));
        }
    }
}
