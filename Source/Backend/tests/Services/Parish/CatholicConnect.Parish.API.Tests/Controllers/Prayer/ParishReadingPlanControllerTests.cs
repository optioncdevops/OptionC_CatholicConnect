namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ParishReadingPlanController"/>: protected by the token and the Prayer Content feature (132), its actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class ParishReadingPlanControllerTests
    {
        private readonly FakeStaffContentServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ParishReadingPlanController Create()
        {
            return new ParishReadingPlanController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Content feature, declares exactly its actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerContentFeature_AndDeclaresItsActions()
        {
            var controller = typeof(ParishReadingPlanController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerContent, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(4, actions.Length);
            Assert.Contains(nameof(ParishReadingPlanController.GetParishReadingPlans), actions);
            Assert.Contains(nameof(ParishReadingPlanController.SaveParishReadingPlan), actions);
            Assert.Contains(nameof(ParishReadingPlanController.DeleteParishReadingPlan), actions);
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
            var controller = typeof(ParishReadingPlanController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ParishReadingPlanController.GetParishReadingPlans)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(ParishReadingPlanController.SaveParishReadingPlan)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(ParishReadingPlanController.DeleteParishReadingPlan)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ParishReadingPlanController.GetParishReadingPlan)));
            Assert.NotNull(controller.GetMethod(nameof(ParishReadingPlanController.GetParishReadingPlans))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(ParishReadingPlanController.SaveParishReadingPlan))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(ParishReadingPlanController.DeleteParishReadingPlan))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(ParishReadingPlanDTO), typeof(ParishReadingPlanQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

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
            var query = new ParishReadingPlanQueryDTO();
            var input = new ParishReadingPlanDTO { Id = 5 };

            await controller.GetParishReadingPlans(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveParishReadingPlan(input);
            Assert.Same(input, _service.LastArgument);
            await controller.DeleteParishReadingPlan(5);
            Assert.Equal(5, _service.LastArgument);
            await controller.GetParishReadingPlan(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal([nameof(IParishReadingPlanService.GetParishReadingPlansAsync), nameof(IParishReadingPlanService.SaveParishReadingPlanAsync), nameof(IParishReadingPlanService.DeleteParishReadingPlanAsync), nameof(IParishReadingPlanService.GetParishReadingPlanAsync)], _service.Calls);
        }

        /// <summary>The save maps 201 and 409, and the delete maps 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().SaveParishReadingPlan(new ParishReadingPlanDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Exist };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().SaveParishReadingPlan(new ParishReadingPlanDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteParishReadingPlan(9)));
        }
    }
}
