namespace CatholicConnect.Donor.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: each action calls its service method once with the bound body, maps the status of
    /// the ResultArgs to the HTTP answer, and only SignIn, ForgotPassword and ResetPassword are anonymous.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeServices _service = new();

        private AuthenticationController Controller()
        {
            return new AuthenticationController(_service, _service);
        }

        [Fact]
        public void Class_RequiresAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.SignIn), true)]
        [InlineData(nameof(AuthenticationController.ForgotPassword), true)]
        [InlineData(nameof(AuthenticationController.ResetPassword), true)]
        [InlineData(nameof(AuthenticationController.SelectOrganization), false)]
        [InlineData(nameof(AuthenticationController.SwitchRole), false)]
        [InlineData(nameof(AuthenticationController.ChangePassword), false)]
        [InlineData(nameof(AuthenticationController.GetSession), false)]
        public void Action_IsAnonymousOnlyWhenItMustBeReachableBeforeSignIn(string action, bool anonymous)
        {
            Assert.Equal(anonymous, ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), action).Length == 1);
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "user@example.org", Password = "secret" };

            var result = await Controller().SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = DonorMessages.SignInFailed };

            var result = await Controller().SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignIn_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DonorMessages.AccountDeactivated };

            var result = await Controller().SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SelectOrganization_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DonorMessages.OrganizationNotAllowed };
            var input = new SelectOrganizationDTO { OrganizationId = 1047 };

            var result = await Controller().SelectOrganization(input);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SelectOrganizationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SwitchRole_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DonorMessages.RoleNotHeld };

            var result = await Controller().SwitchRole(new SwitchRoleDTO { RoleId = 1 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SwitchRoleAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSession_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.CurrentPasswordIncorrect };

            var result = await Controller().ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChangePasswordAsync)], _service.Calls);
        }

        [Fact]
        public async Task ForgotPassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ForgotPasswordDTO { Email = "user@example.org" };

            var result = await Controller().ForgotPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ForgotPasswordAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ResetPassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.ResetLinkInvalid };

            var result = await Controller().ResetPassword(new ResetPasswordDTO());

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
            _service.Answer = new ResultArgs { StatusCode = serviceCode, StatusMessage = DonorMessages.LaunchFailed };

            var result = await new AuthenticationController(_service, _service).AuthenticateLaunch(new CfrLaunchDTO { Code = "code" });

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }
    }
}
