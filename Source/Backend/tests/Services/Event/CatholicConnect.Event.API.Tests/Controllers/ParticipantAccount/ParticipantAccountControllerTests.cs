namespace CatholicConnect.Event.API.Tests.Controllers.ParticipantAccount
{
    /// <summary>
    /// Tests for <see cref="ParticipantAccountController"/>: the class accepts only the participant token (the Participant scheme, never a staff token) except
    /// SignUp and SignIn, which are anonymous on purpose; each action has its verb, calls its service method once with the bound body and maps the status of the
    /// ResultArgs to the HTTP answer; no body carries a participant, a role or an audit field.
    /// </summary>
    public class ParticipantAccountControllerTests
    {
        private readonly FakeParticipantAccountService _service = new();

        private ParticipantAccountController Controller()
        {
            return new ParticipantAccountController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresTheParticipantTokenOnly()
        {
            var authorize = typeof(ParticipantAccountController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Equal(ParticipantAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(typeof(ParticipantAccountController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(ParticipantAccountController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignUp)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.ChangePassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SendVerificationCode)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.VerifyEmail)));
        }

        [Fact]
        public void OnlySignUpAndSignIn_AreAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignUp)));
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignIn)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.GetProfile)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.ChangePassword)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SendVerificationCode)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.VerifyEmail)));
        }

        [Fact]
        public void Bodies_CarryNoParticipantNoRoleAndNoAuditField()
        {
            foreach (var type in new[] { typeof(ParticipantSignUpDTO), typeof(VerifyEmailDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParticipantId", names);
                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("RoleId", names);
                Assert.DoesNotContain("IsActive", names);
                Assert.DoesNotContain("EmailVerified", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetCaptcha_IsAnAnonymousRateLimitedGet_AndReturnsOk()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.GetCaptcha)));
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.GetCaptcha)));
            Assert.Single(ActionResults.AttributesOf<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>(typeof(ParticipantAccountController), nameof(ParticipantAccountController.GetCaptcha)));

            var result = await Controller().GetCaptcha();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.GetCaptchaAsync)], _service.Calls);
        }

        [Fact]
        public async Task SignUp_CaptchaFails_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EventMessages.CaptchaFailed };

            var result = await Controller().SignUp(new ParticipantSignUpDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.GetProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetProfile_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignUp_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new ParticipantSignUpDTO();

            var result = await Controller().SignUp(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.SignUpAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignUp_EmailExists_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().SignUp(new ParticipantSignUpDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "user@example.org", Password = "x" };

            var result = await Controller().SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SignIn_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().SignIn(new SignInDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ChangePassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChangePasswordDTO();

            var result = await Controller().ChangePassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.ChangePasswordAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChangePassword_CurrentPasswordWrong_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SendVerificationCode_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().SendVerificationCode();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.SendVerificationCodeAsync)], _service.Calls);
        }

        [Fact]
        public async Task SendVerificationCode_AlreadyVerified_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().SendVerificationCode();

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task VerifyEmail_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new VerifyEmailDTO { Code = "123456" };

            var result = await Controller().VerifyEmail(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantAccountService.VerifyEmailAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task VerifyEmail_CodeWrong_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().VerifyEmail(new VerifyEmailDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
