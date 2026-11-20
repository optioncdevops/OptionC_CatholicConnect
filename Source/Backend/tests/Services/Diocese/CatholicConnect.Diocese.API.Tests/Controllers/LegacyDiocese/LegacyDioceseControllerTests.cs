namespace CatholicConnect.Diocese.API.Tests.Controllers.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseController"/>: a token is required, the route is api/v1/Legacy/{legacyController}/{legacyAction},
    /// each action has its verb and passes the route values and its own HTTP method to the guard, then hands the guard's answer to the forwarder.
    /// </summary>
    public class LegacyDioceseControllerTests
    {
        private readonly FakeLegacyDioceseService _service = new();

        private readonly FakeLegacyDioceseForwarder _forwarder = new();

        private LegacyDioceseController Controller()
        {
            return new LegacyDioceseController(_service, _forwarder) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static LegacyForwardDTO Call()
        {
            return new LegacyForwardDTO { LegacyController = "CatholicSchool", LegacyAction = "GetList" };
        }

        [Fact]
        public void Class_RequiresAToken()
        {
            Assert.NotNull(typeof(LegacyDioceseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Empty(typeof(LegacyDioceseController).GetMethods().SelectMany(method => method.GetCustomAttributes<AllowAnonymousAttribute>()));
        }

        [Theory]
        [InlineData(nameof(LegacyDioceseController.ForwardLegacyGet), typeof(HttpGetAttribute))]
        [InlineData(nameof(LegacyDioceseController.ForwardLegacyPost), typeof(HttpPostAttribute))]
        [InlineData(nameof(LegacyDioceseController.ForwardLegacyPut), typeof(HttpPutAttribute))]
        [InlineData(nameof(LegacyDioceseController.ForwardLegacyDelete), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerbAndTheAbsoluteLegacyRoute(string action, Type verb)
        {
            var route = Assert.Single(typeof(LegacyDioceseController).GetMethod(action)!.GetCustomAttributes<HttpMethodAttribute>());

            Assert.IsType(verb, route);
            Assert.Equal("~/api/v1/Legacy/{legacyController}/{legacyAction}", route.Template);
            Assert.Equal(Constant.ApiRouteConstants.LegacyForward, route.Template);
        }

        [Fact]
        public async Task ForwardLegacyGet_PassesTheRouteAndGetThenForwardsTheGuardAnswer()
        {
            var input = Call();

            var result = await Controller().ForwardLegacyGet(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastInput);
            Assert.Equal(HttpMethod.Get, _service.LastMethod);
            Assert.Same(_service.Answer, _forwarder.Received);
            Assert.Equal(APIHttpType.HttpGet, _forwarder.ReceivedType);
        }

        [Fact]
        public async Task ForwardLegacyPost_PassesPost()
        {
            await Controller().ForwardLegacyPost(Call());

            Assert.Equal(HttpMethod.Post, _service.LastMethod);
            Assert.Same(_service.Answer, _forwarder.Received);
            Assert.Equal(APIHttpType.HttpPost, _forwarder.ReceivedType);
        }

        [Fact]
        public async Task ForwardLegacyPut_PassesPut()
        {
            await Controller().ForwardLegacyPut(Call());

            Assert.Equal(HttpMethod.Put, _service.LastMethod);
            Assert.Equal(APIHttpType.HttpPut, _forwarder.ReceivedType);
        }

        [Fact]
        public async Task ForwardLegacyDelete_PassesDelete()
        {
            await Controller().ForwardLegacyDelete(Call());

            Assert.Equal(HttpMethod.Delete, _service.LastMethod);
            Assert.Equal(APIHttpType.HttpDelete, _forwarder.ReceivedType);
        }
    }
}
