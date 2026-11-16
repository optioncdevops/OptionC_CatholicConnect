namespace CatholicConnect.Diocese.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for the forgot / reset password actions of <see cref="AuthenticationController"/>: each one is a POST that is reachable without a token (the user cannot sign in),
    /// calls its service method once with the bound body and maps the status of the ResultArgs to the HTTP answer; no body carries an identity or audit value.
    /// </summary>
    public class PasswordResetControllerTests
    {
        private readonly FakePasswordResetService _resetService = new();

        private AuthenticationController Controller()
        {
            return new AuthenticationController(new FakeServices(), _resetService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void ForgotPasswordAndResetPassword_AreAnonymousPosts()
        {
            foreach (string action in new[] { nameof(AuthenticationController.ForgotPassword), nameof(AuthenticationController.ResetPassword) })
            {
                Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), action));
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), action));
            }
        }

        [Fact]
        public void Bodies_DoNotCarryAnIdentityOrAnAuditValue()
        {
            foreach (var type in new[] { typeof(ForgotPasswordDTO), typeof(ResetPasswordDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task ForgotPassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ForgotPasswordDTO { Email = "user@example.org" };

            var result = await Controller().ForgotPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ForgotPasswordAsync)], _resetService.Calls);
            Assert.Same(input, _resetService.LastArgument);
        }

        [Fact]
        public async Task ForgotPassword_ServiceFails_Returns500()
        {
            _resetService.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().ForgotPassword(new ForgotPasswordDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ResetPassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ResetPasswordDTO { Token = "abc", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await Controller().ResetPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ResetPasswordAsync)], _resetService.Calls);
            Assert.Same(input, _resetService.LastArgument);
        }

        [Fact]
        public async Task ResetPassword_InvalidToken_Returns422()
        {
            _resetService.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.ResetLinkInvalid };

            var result = await Controller().ResetPassword(new ResetPasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
