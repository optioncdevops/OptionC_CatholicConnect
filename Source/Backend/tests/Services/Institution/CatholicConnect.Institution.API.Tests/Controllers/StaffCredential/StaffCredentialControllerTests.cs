namespace CatholicConnect.Institution.API.Tests.Controllers.StaffCredential
{
    /// <summary>
    /// Tests for <see cref="StaffCredentialController"/> (Licences And Certifications and Catechist Certification tabs, IN5): authorized, guarded by the Licences And
    /// Certifications right (feature 12), the verbs and bodies, each action calls its service method once and maps the status, and the copy download answers the file.
    /// </summary>
    public class StaffCredentialControllerTests
    {
        private readonly FakeStaffCredentialService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByCredentials()
        {
            var type = typeof(StaffCredentialController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Credentials, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffCredentialController.GetStaffCredentials)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffCredentialController.GetStaffCredentialById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffCredentialController.GetCredentialTypes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffCredentialController.GetStaffCredentialFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(StaffCredentialController.SaveStaffCredential)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(StaffCredentialController.UpdateStaffCredential)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(StaffCredentialController.DeleteStaffCredential)));
            Assert.NotNull(type.GetMethod(nameof(StaffCredentialController.SaveStaffCredential))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(type.GetMethod(nameof(StaffCredentialController.UpdateStaffCredential))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task GetStaffCredentials_PassesTheQuery()
        {
            var query = new StaffCredentialQueryDTO { StaffId = 12, CredentialKind = 3 };

            var result = await ActionResults.WithContext(new StaffCredentialController(_service)).GetStaffCredentials(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetByIdAndTypes_CallTheirServiceMethods()
        {
            var controller = ActionResults.WithContext(new StaffCredentialController(_service));

            await controller.GetStaffCredentialById(7);
            await controller.GetCredentialTypes(2);

            Assert.Equal([nameof(IStaffCredentialService.GetByIdAsync), nameof(IStaffCredentialService.GetTypesAsync)], _service.Calls);
            Assert.Equal((byte)2, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffCredentialFile_File_AnswersTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/png", FileName = "licence.png" } };

            var result = await ActionResults.WithContext(new StaffCredentialController(_service)).GetStaffCredentialFile(7);

            Assert.Equal("licence.png", Assert.IsType<FileContentResult>(result).FileDownloadName);
        }

        [Fact]
        public async Task SaveStaffCredential_InvalidType_Returns400()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = StaffTrackingMessages.CredentialTypeInvalid };
            var input = new StaffCredentialDTO { StaffId = 12, CredentialKind = 1, CredentialTypeId = 6 };

            var result = await ActionResults.WithContext(new StaffCredentialController(_service)).SaveStaffCredential(input);

            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateAndDelete_MapTheStatus()
        {
            var controller = ActionResults.WithContext(new StaffCredentialController(_service));

            var updated = await controller.UpdateStaffCredential(new StaffCredentialUpdateDTO { Id = 7, CredentialTypeId = 1 });
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var deleted = await controller.DeleteStaffCredential(99);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(deleted));
        }
    }
}
