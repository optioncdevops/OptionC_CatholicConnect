namespace CatholicConnect.Institution.API.Tests.Controllers.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportController"/>: authorized, guarded by the Staff right, the template is a file, the check and confirm are POST forms and map the status.
    /// </summary>
    public class StaffImportControllerTests
    {
        private readonly FakeStaffImportService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByStaff()
        {
            var type = typeof(StaffImportController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Staff, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffImportController.GetStaffTemplate)));
            foreach (string action in new[] { nameof(StaffImportController.ValidateStaffImport), nameof(StaffImportController.CommitStaffImport) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, action));
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            }
        }

        [Fact]
        public async Task GetStaffTemplate_AnswersTheFile()
        {
            var result = await ActionResults.WithContext(new StaffImportController(_service)).GetStaffTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(StaffImportLimits.TemplateFileName, file.FileDownloadName);
        }

        [Fact]
        public async Task ValidateStaffImport_PassesTheUpload()
        {
            var input = new StaffImportDTO();

            var result = await ActionResults.WithContext(new StaffImportController(_service)).ValidateStaffImport(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task CommitStaffImport_NothingToSave_MapsUnprocessable()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Failed };

            var result = await ActionResults.WithContext(new StaffImportController(_service)).CommitStaffImport(new StaffImportDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.CommitImportAsync)], _service.Calls);
        }
    }
}
