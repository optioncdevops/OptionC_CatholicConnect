namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="LiturgicalDayController"/>: protected by the token and the Prayer Content feature (132), its actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class LiturgicalDayControllerTests
    {
        private readonly FakeStaffContentServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private LiturgicalDayController Create()
        {
            return new LiturgicalDayController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature, declares exactly its actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresItsActions()
        {
            var controller = typeof(LiturgicalDayController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(3, actions.Length);
            Assert.Contains(nameof(LiturgicalDayController.GetLiturgicalDays), actions);
            Assert.Contains(nameof(LiturgicalDayController.SaveLiturgicalDay), actions);
            Assert.Contains(nameof(LiturgicalDayController.DeleteLiturgicalDay), actions);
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
            var controller = typeof(LiturgicalDayController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(LiturgicalDayController.GetLiturgicalDays)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(LiturgicalDayController.SaveLiturgicalDay)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(LiturgicalDayController.DeleteLiturgicalDay)));

            Assert.NotNull(controller.GetMethod(nameof(LiturgicalDayController.GetLiturgicalDays))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(LiturgicalDayController.SaveLiturgicalDay))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(LiturgicalDayController.DeleteLiturgicalDay))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(LiturgicalDayDTO), typeof(LiturgicalDayQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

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
            var query = new LiturgicalDayQueryDTO();
            var input = new LiturgicalDayDTO { Id = 5 };

            await controller.GetLiturgicalDays(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveLiturgicalDay(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteLiturgicalDay(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(ILiturgicalDayService.GetLiturgicalDaysAsync), nameof(ILiturgicalDayService.SaveLiturgicalDayAsync), nameof(ILiturgicalDayService.DeleteLiturgicalDayAsync)], _service.Calls);
        }

        /// <summary>The save maps 201 and 409, and the delete maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SaveLiturgicalDay(new LiturgicalDayDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Exist };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SaveLiturgicalDay(new LiturgicalDayDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteLiturgicalDay(9)));
        }
    }
}
