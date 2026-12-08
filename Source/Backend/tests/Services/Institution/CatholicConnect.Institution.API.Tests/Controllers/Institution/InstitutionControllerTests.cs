namespace CatholicConnect.Institution.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionController"/> (Institution Profile, IN22): authorized, guarded by the Institution Profile right, the verbs and the multipart body, each
    /// action calls its service method once and maps the status, and the logo answers the file itself.
    /// </summary>
    public class InstitutionControllerTests
    {
        private readonly FakeInstitutionService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByInstitutionProfile()
        {
            var type = typeof(InstitutionController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.InstitutionProfile, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.UpdateInstitutionProfile)));
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.UpdateInstitutionProfile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task GetInstitutionProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await ActionResults.WithContext(new InstitutionController(_service)).GetInstitutionProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetInstitutionOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await ActionResults.WithContext(new InstitutionController(_service)).GetInstitutionOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetInstitutionLogo_File_AnswersTheImage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await ActionResults.WithContext(new InstitutionController(_service)).GetInstitutionLogo();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
        }

        [Fact]
        public async Task GetInstitutionLogo_NoLogo_ReturnsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await ActionResults.WithContext(new InstitutionController(_service)).GetInstitutionLogo();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitutionProfile_PassesTheFormAndMapsUnprocessable()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = InstitutionProfileMessages.StateRequired };
            var input = new InstitutionDTO { City = "Austin" };

            var result = await ActionResults.WithContext(new InstitutionController(_service)).UpdateInstitutionProfile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
