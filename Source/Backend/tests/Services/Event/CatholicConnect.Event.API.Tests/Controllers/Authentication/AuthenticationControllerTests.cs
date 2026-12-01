namespace CatholicConnect.Event.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: each action calls its service method once with the bound body, maps the status of
    /// the ResultArgs to the HTTP answer, and the sign-in and the sign-in-as actions are the only anonymous ones.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void SignIn_IsAnonymousAndTheSessionActionsAreNot()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SignIn)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SwitchRole)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ChangePassword)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetSession)));
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "user@example.org", Password = "secret" };

            var result = await new AuthenticationController(_service, _service).SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = EventMessages.SignInFailed };

            var result = await new AuthenticationController(_service, _service).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SwitchRole_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = EventMessages.RoleNotHeld };

            var result = await new AuthenticationController(_service, _service).SwitchRole(new SwitchRoleDTO { RoleId = 4 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SwitchRoleAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSession_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AuthenticationController(_service, _service).GetSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.CurrentPasswordIncorrect };

            var result = await new AuthenticationController(_service, _service).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChangePasswordAsync)], _service.Calls);
        }

        [Fact]
        public void ForgotPasswordAndResetPassword_AreAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ForgotPassword)));
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ResetPassword)));
        }

        [Fact]
        public async Task ForgotPassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ForgotPasswordDTO { Email = "user@example.org" };

            var result = await new AuthenticationController(_service, _service).ForgotPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ForgotPasswordAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ResetPassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.ResetLinkInvalid };

            var result = await new AuthenticationController(_service, _service).ResetPassword(new ResetPasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ResetPasswordAsync)], _service.Calls);
        }

        [Fact]
        public void AuthenticateLaunch_IsAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.AuthenticateLaunch)));
        }

        [Fact]
        public async Task AuthenticateLaunch_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CfrLaunchDTO { Code = "code" };

            var result = await new AuthenticationController(_service, _service).AuthenticateLaunch(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.AuthenticateLaunchAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task AuthenticateLaunch_ServiceRefuses_ReturnsTheMatchingStatus(int serviceCode, int httpStatus)
        {
            _service.Answer = new ResultArgs { StatusCode = serviceCode, StatusMessage = EventMessages.LaunchFailed };

            var result = await new AuthenticationController(_service, _service).AuthenticateLaunch(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }
    }
}
