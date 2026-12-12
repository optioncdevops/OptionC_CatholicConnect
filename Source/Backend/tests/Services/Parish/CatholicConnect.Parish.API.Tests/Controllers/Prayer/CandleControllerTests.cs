namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="CandleController"/>: protected by the token and the Prayer Wall feature (131), one POST action that reads the JSON body, carries no parish or user, calls the
    /// service once and maps 201 and 409 to the HTTP answer.
    /// </summary>
    public class CandleControllerTests
    {
        private readonly FakePrayerDayServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private CandleController Create()
        {
            return new CandleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature and declares only LightCandle, a POST that binds the body.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresOnlyLightCandle()
        {
            var controller = typeof(CandleController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(CandleController.LightCandle)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(CandleController.LightCandle)));
            Assert.NotNull(controller.GetMethod(nameof(CandleController.LightCandle))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Equal(["Intention"], typeof(CandleDTO).GetProperties().Select(property => property.Name));
        }

        /// <summary>The action passes the body to the service and maps 201 and 409.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task LightCandle_PassesTheBody_AndMapsTheStatus()
        {
            var body = new CandleDTO { Intention = "Peace" };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.CandleLit };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().LightCandle(body)));
            Assert.Same(body, _service.LastArgument);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.CandleAlreadyBurning };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().LightCandle(body)));
            Assert.Equal([nameof(ICandleService.LightAsync), nameof(ICandleService.LightAsync)], _service.Calls);
        }
    }
}
