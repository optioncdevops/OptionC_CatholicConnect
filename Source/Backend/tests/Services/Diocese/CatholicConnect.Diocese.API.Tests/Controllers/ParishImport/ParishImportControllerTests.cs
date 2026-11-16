namespace CatholicConnect.Diocese.API.Tests.Controllers.ParishImport
{
    /// <summary>
    /// Tests for <see cref="ParishImportController"/>: the class is protected by the token and the Parish right, each action has its verb, the uploads read a form, each action
    /// calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and the template action answers the file itself.
    /// </summary>
    public class ParishImportControllerTests
    {
        private readonly FakeParishImportService _service = new();

        private ParishImportController Controller()
        {
            return new ParishImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheParishRight()
        {
            Assert.NotNull(typeof(ParishImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Parish, typeof(ParishImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishImportController), nameof(ParishImportController.GetParishTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishImportController), nameof(ParishImportController.ValidateParishImport)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishImportController), nameof(ParishImportController.CommitParishImport)));
        }

        [Theory]
        [InlineData(nameof(ParishImportController.ValidateParishImport))]
        [InlineData(nameof(ParishImportController.CommitParishImport))]
        public void UploadActions_ReadTheirBodyAsAForm(string action)
        {
            var parameter = typeof(ParishImportController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Request_DoesNotCarryADioceseOrAnAuditValue()
        {
            string[] names = [.. typeof(ParishImportDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["File"], names);
        }

        [Fact]
        public async Task GetParishTemplate_ServiceReturnsAFile_ReturnsTheWorkbookFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = ParishImportLimits.ContentType, FileName = ParishImportLimits.TemplateFileName } };

            var result = await Controller().GetParishTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ParishImportLimits.ContentType, file.ContentType);
            Assert.Equal(ParishImportLimits.TemplateFileName, file.FileDownloadName);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IParishImportService.GetImportTemplateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetParishTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().GetParishTemplate();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ValidateParishImport_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishImportDTO();

            var result = await Controller().ValidateParishImport(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishImportService.ValidateImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ValidateParishImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ValidateParishImport(new ParishImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CommitParishImport_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DioceseMessages.ImportSaved, ResultData = new ParishImportCommitResult { ImportedRows = 3 } };
            var input = new ParishImportDTO();

            var result = await Controller().CommitParishImport(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishImportService.CommitImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CommitParishImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().CommitParishImport(new ParishImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
