namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: each action calls its service method once with the bound body, maps the status of
    /// the ResultArgs to the HTTP answer, and only SignIn is anonymous.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeAuthenticationService _service = new();

        [Fact]
        public void Class_RequiresAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void SignIn_IsTheOnlyAnonymousAction()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SignIn)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ChangePassword)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetSession)));
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ChangePassword)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetSession)));
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "user@example.org", Password = "secret" };

            var result = await new AuthenticationController(_service).SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ParishAcutisMessages.SignInFailed };

            var result = await new AuthenticationController(_service).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignIn_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishAcutisMessages.AccountLocked };

            var result = await new AuthenticationController(_service).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSession_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AuthenticationController(_service).GetSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSession_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new AuthenticationController(_service).GetSession();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.CurrentPasswordIncorrect };

            var result = await new AuthenticationController(_service).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChangePasswordAsync)], _service.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await new AuthenticationController(_service).ChangePassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
