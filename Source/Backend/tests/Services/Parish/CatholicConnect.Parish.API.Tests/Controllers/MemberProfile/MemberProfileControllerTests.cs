namespace CatholicConnect.Parish.API.Tests.Controllers.MemberProfile
{
    /// <summary>
    /// Tests for <see cref="MemberProfileController"/>: the class is protected by the token and has no feature right (My Profile is the account menu's page),
    /// no action is anonymous, each action has its verb, the upload reads a form, no request carries a user or a stored file name, each action calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and the photo action answers the file itself,
    /// also when it runs through the real MemberProfileService.
    /// </summary>
    public class MemberProfileControllerTests
    {
        private readonly FakeMemberProfileService _service = new();

        /// <summary>Builds the controller on the fake service.</summary>
        /// <returns>The controller.</returns>
        private MemberProfileController Controller()
        {
            return Controller(_service);
        }

        /// <summary>Builds the controller on a service.</summary>
        /// <param name="service">The service.</param>
        /// <returns>The controller.</returns>
        private static MemberProfileController Controller(IMemberProfileService service)
        {
            return new MemberProfileController(service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>Builds the real service on fakes of its repository and file handler.</summary>
        /// <param name="repository">The repository.</param>
        /// <param name="files">The file handler.</param>
        /// <param name="userId">The signed-in user (0: no user).</param>
        /// <returns>The service.</returns>
        private static MemberProfileService RealService(FakeMemberProfileRepository repository, FakeReadOnlyFileHandlerService files, int userId = 7)
        {
            return new MemberProfileService(repository, files, new UserContextData { UserId = userId, ParishId = 12, RoleId = 10 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<MemberProfileService>.Instance);
        }

        /// <summary>The class needs a token and no feature right, and is not anonymous.</summary>
        [Fact]
        public void Class_RequiresATokenAndNoFeatureRight()
        {
            Assert.NotNull(typeof(MemberProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(MemberProfileController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(typeof(MemberProfileController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        /// <summary>Each action has its verb and none is anonymous.</summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNoneIsAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberProfileController), nameof(MemberProfileController.GetMyMemberProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberProfileController), nameof(MemberProfileController.GetMyMemberPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MemberProfileController), nameof(MemberProfileController.UploadMyMemberPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MemberProfileController), nameof(MemberProfileController.UpdateMyMemberContact)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MemberProfileController), nameof(MemberProfileController.RemoveMyMemberPhoto)));
            foreach (var method in typeof(MemberProfileController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MemberProfileController), method.Name));
            }
        }

        /// <summary>The upload reads a form, the contact a body and the photo read its member from the query string.</summary>
        [Fact]
        public void Actions_BindTheirArgumentsFromTheExpectedSource()
        {
            Assert.NotNull(typeof(MemberProfileController).GetMethod(nameof(MemberProfileController.UploadMyMemberPhoto))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(MemberProfileController).GetMethod(nameof(MemberProfileController.UpdateMyMemberContact))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(MemberProfileController).GetMethod(nameof(MemberProfileController.GetMyMemberPhoto))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a user, a member of the account or a stored file name.</summary>
        [Fact]
        public void Requests_DoNotCarryAUserOrAStoredFileName()
        {
            foreach (var type in new[] { typeof(MemberProfileContactDTO), typeof(ProfilePhotoDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("MemberId", names);
                Assert.DoesNotContain("PhotoFileName", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        /// <summary>The profile answers 200 and calls its service method once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyMemberProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberProfileService.GetOwnProfileAsync)], _service.Calls);
        }

        /// <summary>An account without a member answers 404 with the body of the service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberProfile_NoMember_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.MemberPortalNotAMember };

            var result = await Controller().GetMyMemberProfile();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        /// <summary>A photo the service returns is answered as the image file, with the member passed on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = ParishFilePaths.JpegContentType } };

            var result = await Controller().GetMyMemberPhoto(5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ParishFilePaths.JpegContentType, file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IMemberProfileService.GetPhotoAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        /// <summary>A missing photo answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMyMemberPhoto(null);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Null(_service.LastArgument);
        }

        /// <summary>Through the real service a stored PNG is answered as an image/png file that the browser must not sniff.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberPhoto_ThroughTheService_AnswersTheStoredPngWithNoSniff()
        {
            byte[] content = [0x89, 0x50, 0x4E, 0x47];
            var repository = new FakeMemberProfileRepository { PhotoFileName = "stored.png" };
            var files = new FakeReadOnlyFileHandlerService();
            files.Files[$"{ParishFilePaths.MemberPhotoFolder}/stored.png"] = content;
            var controller = Controller(RealService(repository, files));

            var result = await controller.GetMyMemberPhoto(null);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ParishFilePaths.PngContentType, file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        /// <summary>Through the real service a request without a user answers 401 and reads no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMemberProfile_ThroughTheServiceWithoutAUser_Returns401WithoutReadingData()
        {
            var repository = new FakeMemberProfileRepository();

            var result = await Controller(RealService(repository, new FakeReadOnlyFileHandlerService(), userId: 0)).GetMyMemberProfile();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
            Assert.Equal(0, repository.Calls);
        }

        /// <summary>Through the real service a contact change refused by General Settings answers 403.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateMyMemberContact_ThroughTheServiceNotAllowed_Returns403()
        {
            var repository = new FakeMemberProfileRepository { Outcome = new MemberProfileSaveResult { Result = (int)MemberProfileSaveStatus.NotAllowed } };

            var result = await Controller(RealService(repository, new FakeReadOnlyFileHandlerService())).UpdateMyMemberContact(new MemberProfileContactDTO { Mobile = "5551234567" });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal(ParishMessages.MemberContactUpdateNotAllowed, Assert.IsType<ResultArgs>(Assert.IsType<ObjectResult>(result).Value).StatusMessage);
        }

        /// <summary>The upload answers 200 and passes the form to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UploadMyMemberPhoto_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new ProfilePhotoDTO();

            var result = await Controller().UploadMyMemberPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberProfileService.UploadPhotoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>A refused upload keeps the status of the service.</summary>
        /// <param name="code">The status code of the service.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UploadMyMemberPhoto_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UploadMyMemberPhoto(new ProfilePhotoDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>The contact save answers 200 and passes the body to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateMyMemberContact_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new MemberProfileContactDTO { Mobile = "5551234567" };

            var result = await Controller().UpdateMyMemberContact(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberProfileService.UpdateOwnContactAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>The removal answers 200 and calls its service method once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveMyMemberPhoto_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemoveMyMemberPhoto();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberProfileService.RemovePhotoAsync)], _service.Calls);
        }

        /// <summary>A removal without a photo answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveMyMemberPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().RemoveMyMemberPhoto();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
