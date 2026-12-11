namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishNovenaController"/>: protected by the token and the Prayer Content feature (132), its actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class ParishNovenaControllerTests
    {
        private readonly FakeStaffContentServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ParishNovenaController Create()
        {
            return new ParishNovenaController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature, declares exactly its actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresItsActions()
        {
            var controller = typeof(ParishNovenaController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(3, actions.Length);
            Assert.Contains(nameof(ParishNovenaController.GetParishNovenas), actions);
            Assert.Contains(nameof(ParishNovenaController.SaveParishNovena), actions);
            Assert.Contains(nameof(ParishNovenaController.DeleteParishNovena), actions);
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
            var controller = typeof(ParishNovenaController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ParishNovenaController.GetParishNovenas)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(ParishNovenaController.SaveParishNovena)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(ParishNovenaController.DeleteParishNovena)));

            Assert.NotNull(controller.GetMethod(nameof(ParishNovenaController.GetParishNovenas))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(ParishNovenaController.SaveParishNovena))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(ParishNovenaController.DeleteParishNovena))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(ParishNovenaDTO), typeof(ParishNovenaQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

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
            var query = new ParishNovenaQueryDTO();
            var input = new ParishNovenaDTO { Id = 5 };

            await controller.GetParishNovenas(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveParishNovena(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteParishNovena(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(IParishNovenaService.GetParishNovenasAsync), nameof(IParishNovenaService.SaveParishNovenaAsync), nameof(IParishNovenaService.DeleteParishNovenaAsync)], _service.Calls);
        }

        /// <summary>The save maps 201 and 409, and the delete maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SaveParishNovena(new ParishNovenaDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Exist };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SaveParishNovena(new ParishNovenaDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteParishNovena(9)));
        }
    }
}
