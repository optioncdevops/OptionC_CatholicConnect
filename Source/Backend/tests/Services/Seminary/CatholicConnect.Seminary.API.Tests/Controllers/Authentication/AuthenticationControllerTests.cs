namespace CatholicConnect.Seminary.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: the class needs a token, only SignIn is anonymous, each action has its verb and calls its service method once with the
    /// bound body, and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeAuthenticationService _service = new();

        private AuthenticationController Controller()
        {
            return new AuthenticationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void OnlySignIn_IsAnonymous()
        {
            var anonymous = typeof(AuthenticationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => method.Name);

            Assert.Equal([nameof(AuthenticationController.SignIn)], anonymous);
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.SignIn), typeof(HttpPostAttribute))]
        [InlineData(nameof(AuthenticationController.ChooseSeminary), typeof(HttpPostAttribute))]
        [InlineData(nameof(AuthenticationController.GetSession), typeof(HttpGetAttribute))]
        [InlineData(nameof(AuthenticationController.GetMySeminaries), typeof(HttpGetAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            var method = typeof(AuthenticationController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(method);
            Assert.Single(method.GetCustomAttributes(verb, false));
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_Returns200AndPassesTheBody()
        {
            var input = new SignInDTO { Email = "john@example.org", Password = "x" };

            var result = await Controller().SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceRefuses_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = SeminaryMessages.SignInFailed };

            var result = await Controller().SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, StatusOf(result));
        }

        [Fact]
        public async Task ChooseSeminary_NotLinked_Returns403AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.NotLinkedToSeminary };
            var input = new ChooseSeminaryDTO { SeminaryId = 4 };

            var result = await Controller().ChooseSeminary(input);

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetSession_CallsTheService()
        {
            var result = await Controller().GetSession();

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMySeminaries_CallsTheService()
        {
            var result = await Controller().GetMySeminaries();

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetMySeminariesAsync)], _service.Calls);
        }
    }
}
