namespace CatholicConnect.Parish.API.Tests.Controllers.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileController"/>: the class is protected by the token and has no feature right (every signed-in user owns a profile), no
    /// action is anonymous, each action has its verb, the upload reads a form, no request carries a user id, each action calls its service method once with
    /// the bound argument and maps the status of the ResultArgs to the HTTP answer, and the photo action answers the file itself.
    /// </summary>
    public class ProfileControllerTests
    {
        private readonly FakeProfileService _service = new();

        private readonly FakeUserSignatureService _signatures = new();

        private ProfileController Controller()
        {
            return new ProfileController(_service, _signatures) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndNoFeatureRight()
        {
            Assert.NotNull(typeof(ProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ProfileController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(typeof(ProfileController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNoneIsAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ProfileController), nameof(ProfileController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ProfileController), nameof(ProfileController.GetOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ProfileController), nameof(ProfileController.GetPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ProfileController), nameof(ProfileController.GetAccountPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ProfileController), nameof(ProfileController.UploadPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ProfileController), nameof(ProfileController.UpdateContact)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ProfileController), nameof(ProfileController.RemovePhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ProfileController), nameof(ProfileController.GetMySignature)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ProfileController), nameof(ProfileController.UploadMySignature)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ProfileController), nameof(ProfileController.RemoveMySignature)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ProfileController), nameof(ProfileController.SendEmailChangeCode)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ProfileController), nameof(ProfileController.ChangeEmail)));
            foreach (var method in typeof(ProfileController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ProfileController), method.Name));
            }
        }

        [Fact]
        public void UploadPhoto_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ProfileController).GetMethod(nameof(ProfileController.UploadPhoto))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Requests_DoNotCarryAUserOrAStoredFileName()
        {
            foreach (var type in new[] { typeof(ContactDTO), typeof(ProfilePhotoDTO), typeof(UserSignatureImageDTO), typeof(SendEmailChangeCodeDTO), typeof(ChangeEmailDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("Id", names);
                Assert.DoesNotContain("PhotoFileName", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetProfile_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task SendEmailChangeCode_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new SendEmailChangeCodeDTO { Email = "new@example.org" };

            var result = await Controller().SendEmailChangeCode(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.SendEmailChangeCodeAsync)], _service.Calls);
        }

        [Fact]
        public async Task SendEmailChangeCode_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.LoginEmailExists };

            var result = await Controller().SendEmailChangeCode(new SendEmailChangeCodeDTO { Email = "taken@example.org" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ChangeEmail_ServiceAnswersWrongCode_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.EmailCodeWrong };

            var result = await Controller().ChangeEmail(new ChangeEmailDTO { Email = "new@example.org", Code = "000000" });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.ChangeEmailAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetPhoto();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
        }

        [Fact]
        public async Task GetPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPhoto();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        /// <summary>The header photo is answered as an image file from its own service call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAccountPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetAccountPhoto();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IProfileService.GetAccountPhotoAsync)], _service.Calls);
        }

        [Fact]
        public async Task UploadPhoto_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ProfilePhotoDTO();

            var result = await Controller().UploadPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.UploadPhotoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UploadPhoto_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UploadPhoto(new ProfilePhotoDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateContact_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ContactDTO { Mobile = "5551234567", MailingAddressLine1 = "1 Main St", MailingCity = "Springfield", MailingCountryId = 1, MailingZipCode = "12345", IsPhysicalSameAsMailing = true };

            var result = await Controller().UpdateContact(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.UpdateContactAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        public async Task UpdateContact_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateContact(new ContactDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RemovePhoto_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemovePhoto();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.RemovePhotoAsync)], _service.Calls);
        }

        [Fact]
        public async Task RemovePhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().RemovePhoto();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public void UploadMySignature_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ProfileController).GetMethod(nameof(ProfileController.UploadMySignature))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetMySignature_ServiceReturnsAFile_ReturnsTheImageFileOfTheOwnScope()
        {
            byte[] content = [1, 2, 3];
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetMySignature();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IUserSignatureService.GetSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Own, _signatures.LastScope);
            Assert.Equal(0, _signatures.LastId);
            Assert.Empty(_service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task GetMySignature_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _signatures.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().GetMySignature();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadMySignature_ServiceSucceeds_ReturnsOkAndPassesTheOwnScopeAndTheBody()
        {
            var input = new UserSignatureImageDTO();
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = DPCommonMessages.SignatureUploaded };

            var result = await Controller().UploadMySignature(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.SaveSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Own, _signatures.LastScope);
            Assert.Equal(0, _signatures.LastId);
            Assert.Same(input, _signatures.LastInput);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UploadMySignature_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _signatures.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UploadMySignature(new UserSignatureImageDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RemoveMySignature_ServiceSucceeds_ReturnsOkForTheOwnScope()
        {
            var result = await Controller().RemoveMySignature();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.DeleteSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Own, _signatures.LastScope);
        }

        [Fact]
        public async Task RemoveMySignature_ServiceAnswersNotFound_Returns404()
        {
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().RemoveMySignature();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
