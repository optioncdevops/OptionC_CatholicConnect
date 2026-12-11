namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="AdorationController"/>: protected by the token and the Prayer Wall feature (131), three actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class AdorationControllerTests
    {
        private readonly FakeLivestreamServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private AdorationController Create()
        {
            return new AdorationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature, declares exactly three actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresThreeActions()
        {
            var controller = typeof(AdorationController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(AdorationController.CancelAdoration), nameof(AdorationController.GetAdoration), nameof(AdorationController.SignUpAdoration)], actions.Order());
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
            var controller = typeof(AdorationController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(AdorationController.GetAdoration)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(AdorationController.SignUpAdoration)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(AdorationController.CancelAdoration)));
            Assert.NotNull(controller.GetMethod(nameof(AdorationController.GetAdoration))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(AdorationController.SignUpAdoration))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(AdorationController.CancelAdoration))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(AdorationDTO), typeof(AdorationQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new AdorationQueryDTO { Date = new DateTime(2026, 12, 11) };
            var input = new AdorationDTO { Id = 5 };

            await controller.GetAdoration(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SignUpAdoration(input);
            Assert.Same(input, _service.LastArgument);
            await controller.CancelAdoration(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(IAdorationService.GetAdorationAsync), nameof(IAdorationService.SignUpAsync), nameof(IAdorationService.CancelAsync)], _service.Calls);
        }

        /// <summary>The sign-up maps 201 and 409, and the cancel maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SignUpAdoration(new AdorationDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.AdorationAlreadySignedUp };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SignUpAdoration(new AdorationDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.AdorationNotSignedUp };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().CancelAdoration(9)));
        }
    }
}
