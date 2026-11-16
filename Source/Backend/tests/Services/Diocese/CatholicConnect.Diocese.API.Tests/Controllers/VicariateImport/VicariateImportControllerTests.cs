namespace CatholicConnect.Diocese.API.Tests.Controllers.VicariateImport
{
    /// <summary>
    /// Tests for <see cref="VicariateImportController"/>: the class is protected by the token and the Vicariate right, each action has its verb, the uploads read a form, each action
    /// calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and the template action answers the file itself.
    /// </summary>
    public class VicariateImportControllerTests
    {
        private readonly FakeVicariateImportService _service = new();

        private VicariateImportController Controller()
        {
            return new VicariateImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheVicariateRight()
        {
            Assert.NotNull(typeof(VicariateImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Vicariate, typeof(VicariateImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(VicariateImportController), nameof(VicariateImportController.GetVicariateTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(VicariateImportController), nameof(VicariateImportController.ValidateVicariateImport)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(VicariateImportController), nameof(VicariateImportController.CommitVicariateImport)));
        }

        [Theory]
        [InlineData(nameof(VicariateImportController.ValidateVicariateImport))]
        [InlineData(nameof(VicariateImportController.CommitVicariateImport))]
        public void UploadActions_ReadTheirBodyAsAForm(string action)
        {
            var parameter = typeof(VicariateImportController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Request_DoesNotCarryADioceseOrAnAuditValue()
        {
            string[] names = [.. typeof(VicariateImportDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["File"], names);
        }

        [Fact]
        public async Task GetVicariateTemplate_ServiceReturnsAFile_ReturnsTheWorkbookFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = VicariateImportLimits.ContentType, FileName = VicariateImportLimits.TemplateFileName } };

            var result = await Controller().GetVicariateTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(VicariateImportLimits.ContentType, file.ContentType);
            Assert.Equal(VicariateImportLimits.TemplateFileName, file.FileDownloadName);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IVicariateImportService.GetImportTemplateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetVicariateTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().GetVicariateTemplate();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ValidateVicariateImport_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new VicariateImportDTO();

            var result = await Controller().ValidateVicariateImport(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateImportService.ValidateImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ValidateVicariateImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ValidateVicariateImport(new VicariateImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CommitVicariateImport_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DioceseMessages.ImportSaved, ResultData = new VicariateImportCommitResult { ImportedRows = 3 } };
            var input = new VicariateImportDTO();

            var result = await Controller().CommitVicariateImport(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateImportService.CommitImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CommitVicariateImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().CommitVicariateImport(new VicariateImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
