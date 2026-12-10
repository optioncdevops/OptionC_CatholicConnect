namespace CatholicConnect.Institution.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: the class needs a token of this service's default scheme, only SignIn, AuthenticateLaunch, ForgotPassword and SetPassword
    /// are anonymous and rate limited, ChangePassword carries the Change Password right, the actions carry their verbs and bodies, no request carries a scope, and each action
    /// calls its service method once with the bound body and maps the status.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeAuthenticationService _service = new();
        private readonly FakeCfrLaunchService _launch = new();

        private AuthenticationController Controller()
        {
            return ActionResults.WithContext(new AuthenticationController(_service));
        }

        [Fact]
        public void Class_IsAuthorizedWithTheDefaultSchemeOfTheService()
        {
            var authorize = typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Null(typeof(AuthenticationController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_OnlyTheCredentialActionsAreAnonymousAndRateLimited()
        {
            string[] anonymous = [nameof(AuthenticationController.SignIn), nameof(AuthenticationController.AuthenticateLaunch), nameof(AuthenticationController.ForgotPassword), nameof(AuthenticationController.SetPassword)];
            foreach (var method in typeof(AuthenticationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                bool isAnonymous = anonymous.Contains(method.Name);
                Assert.Equal(isAnonymous, method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
                Assert.Equal(isAnonymous, method.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName == InstitutionRateLimit.CredentialsPolicy);
            }
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndTheChangePasswordRight()
        {
            var type = typeof(AuthenticationController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(AuthenticationController.GetSession)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(AuthenticationController.GetInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.AuthenticateLaunch)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.SelectInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.ForgotPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.SetPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.ChangePassword)));
            Assert.Equal(InstitutionFeature.ChangePassword, type.GetMethod(nameof(AuthenticationController.ChangePassword))!.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(type.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(type.GetMethod(nameof(AuthenticationController.GetSession))!.GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Requests_DoNotCarryAScopeRoleOrAuditColumn()
        {
            foreach (var type in new[] { typeof(SignInDTO), typeof(ForgotPasswordDTO), typeof(SelectInstitutionDTO), typeof(CfrLaunchDTO), typeof(SetPasswordDTO), typeof(ChangePasswordDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("PortalRole", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "admin@example.org", Password = "Secret!1" };

            var result = await Controller().SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceRefuses_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = InstitutionMessages.SignInFailed };

            var result = await Controller().SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task AuthenticateLaunch_CallsTheLaunchServiceOnce()
        {
            var input = new CfrLaunchDTO { Code = "abc", EntityId = 12 };

            var result = await Controller().AuthenticateLaunch(input, _launch);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICfrLaunchService.AuthenticateLaunchAsync)], _launch.Calls);
            Assert.Same(input, _launch.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task AuthenticateLaunch_NullService_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Controller().AuthenticateLaunch(new CfrLaunchDTO(), null!));
        }

        [Fact]
        public async Task SelectInstitution_AnotherInstitution_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = InstitutionMessages.InstitutionAccessDenied };
            var input = new SelectInstitutionDTO { InstitutionId = 99 };

            var result = await Controller().SelectInstitution(input);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetSession_And_GetInstitutions_CallTheirServiceMethods()
        {
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetSession()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutions()));

            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync), nameof(IAuthenticationService.GetInstitutionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task ForgotPassword_PassesTheBody()
        {
            var input = new ForgotPasswordDTO { Email = "admin@example.org" };

            var result = await Controller().ForgotPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetPassword_InvalidLink_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = InstitutionMessages.SetPasswordLinkInvalid };
            var input = new SetPasswordDTO { Token = "t" };

            var result = await Controller().SetPassword(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChangePassword_PassesTheBody()
        {
            var input = new ChangePasswordDTO { CurrentPassword = "Old!1234", NewPassword = "New!1234", ConfirmPassword = "New!1234" };

            var result = await Controller().ChangePassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChangePasswordAsync)], _service.Calls);
        }
    }
}
