namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: each action calls its service method once with the bound body, maps the status of
    /// the ResultArgs to the HTTP answer, and the sign-in and the reset actions are the only anonymous ones.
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
        public void SignIn_IsAnonymousAndTheSessionAndPasswordChangeActionsAreNot()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SignIn)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ChangePassword)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetSession)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetProfile)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetMyPhoto)));
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.ChangePassword)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetSession)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetMyPhoto)));
        }

        [Fact]
        public void Class_HasNoFeatureRight_SoAnySignedInUserCanReadOwnProfileAndPhoto()
        {
            Assert.Null(typeof(AuthenticationController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetProfile)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.GetMyPhoto)));
        }

        [Fact]
        public void GetProfileAndGetMyPhoto_TakeNoArgument_SoTheUserIsNeverARequestValue()
        {
            Assert.Empty(typeof(AuthenticationController).GetMethod(nameof(AuthenticationController.GetProfile))!.GetParameters());
            Assert.Empty(typeof(AuthenticationController).GetMethod(nameof(AuthenticationController.GetMyPhoto))!.GetParameters());
        }

        [Fact]
        public async Task GetProfile_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await new AuthenticationController(_service, new FakePasswordResetService()).GetProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetProfileAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetProfile_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).GetProfile();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMyPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } }.GetMyPhoto();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IAuthenticationService.GetMyPhotoAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyPhoto_ServiceAnswersNotFound_Returns404WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } }.GetMyPhoto();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SignInDTO { Email = "user@example.org", Password = "secret" };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SignIn_PassesTheClientAddressAndBrowserOfTheRequestToTheService()
        {
            var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.7");
            context.Request.Headers.UserAgent = "Mozilla/5.0 Test";
            var controller = new AuthenticationController(_service, new FakePasswordResetService()) { ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = context } };

            await controller.SignIn(new SignInDTO { Email = "user@example.org", Password = "secret" });

            Assert.Equal("198.51.100.7", _service.SignInClient?.IpAddress);
            Assert.Equal("Mozilla/5.0 Test", _service.SignInClient?.Browser);
        }

        [Fact]
        public async Task SignIn_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ParishAcutisMessages.SignInFailed };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SignIn_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishAcutisMessages.AccountLocked };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSession_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AuthenticationController(_service, new FakePasswordResetService()).GetSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSession_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).GetSession();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.CurrentPasswordIncorrect };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChangePasswordAsync)], _service.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).ChangePassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(422)]
        [InlineData(500)]
        public async Task SignIn_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).SignIn(new SignInDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetSession_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).GetSession();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
