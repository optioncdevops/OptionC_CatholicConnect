namespace CatholicConnect.Diocese.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionImportController"/>: the class is protected by the token and the Institutions feature (73), the uploads read a form, the template is answered as a file, and each upload calls its service method once.
    /// </summary>
    public class InstitutionImportControllerTests
    {
        private readonly FakeInstitutionImportService _importService = new();

        private InstitutionImportController ImportController()
        {
            return new InstitutionImportController(_importService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeature()
        {
            var controller = typeof(InstitutionImportController);
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Institutions, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBodies()
        {
            var importType = typeof(InstitutionImportController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(importType, nameof(InstitutionImportController.GetInstitutionTemplate)));
            Assert.NotNull(importType.GetMethod(nameof(InstitutionImportController.ValidateInstitutionImport))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(importType.GetMethod(nameof(InstitutionImportController.CommitInstitutionImport))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetInstitutionTemplate_ServiceReturnsAFile_ReturnsTheWorkbookFile()
        {
            byte[] content = [1, 2, 3];
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = InstitutionImportLimits.ContentType, FileName = InstitutionImportLimits.TemplateFileName } };

            var result = await ImportController().GetInstitutionTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(InstitutionImportLimits.TemplateFileName, file.FileDownloadName);
            Assert.Equal(content, file.FileContents);
        }

        [Fact]
        public async Task ImportUploads_CallTheirServiceMethods()
        {
            var input = new InstitutionImportDTO();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ImportController().ValidateInstitutionImport(input)));
            Assert.Same(input, _importService.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ImportController().CommitInstitutionImport(input)));
            Assert.Equal([nameof(IInstitutionImportService.ValidateImportAsync), nameof(IInstitutionImportService.CommitImportAsync)], _importService.Calls);
        }
    }
}
