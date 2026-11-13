namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Authentication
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
            return new AuthenticationController(new FakeAuthenticationService(), _resetService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.ForgotPassword))]
        [InlineData(nameof(AuthenticationController.ValidateResetToken))]
        [InlineData(nameof(AuthenticationController.ResetPassword))]
        public void Action_IsAnAnonymousPost(string action)
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), action));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), action));
        }

        [Fact]
        public void Actions_UseTheCatalogNames()
        {
            Assert.Equal(ApiActionName.ParishAcutis.ForgotPassword, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ForgotPassword))).Name);
            Assert.Equal(ApiActionName.ParishAcutis.ValidateResetToken, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ValidateResetToken))).Name);
            Assert.Equal(ApiActionName.ParishAcutis.ResetPassword, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ResetPassword))).Name);
        }

        [Fact]
        public void Bodies_CarryNoIdentityAuditOrPasswordHashValue()
        {
            foreach (var type in new[] { typeof(ForgotPasswordDTO), typeof(ValidateResetTokenDTO), typeof(ResetPasswordDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("PasswordHash", names);
                Assert.DoesNotContain("TokenHash", names);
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
        public async Task ValidateResetToken_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ValidateResetTokenDTO { Token = "abc" };

            var result = await Controller().ValidateResetToken(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPasswordResetService.ValidateResetTokenAsync)], _resetService.Calls);
            Assert.Same(input, _resetService.LastArgument);
        }

        [Fact]
        public async Task ValidateResetToken_InvalidToken_Returns422()
        {
            _resetService.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.ResetLinkInvalid };

            var result = await Controller().ValidateResetToken(new ValidateResetTokenDTO { Token = "abc" });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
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
            _resetService.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.ResetLinkInvalid };

            var result = await Controller().ResetPassword(new ResetPasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
