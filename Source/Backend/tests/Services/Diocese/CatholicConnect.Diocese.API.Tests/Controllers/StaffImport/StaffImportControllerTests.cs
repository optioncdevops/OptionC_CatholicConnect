namespace CatholicConnect.Diocese.API.Tests.Controllers.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportController"/>: the class is protected by the token and the Parish right, each action has its verb, the uploads read a form, each action
    /// calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and the template action answers the file itself.
    /// </summary>
    public class StaffImportControllerTests
    {
        private readonly FakeStaffImportService _service = new();

        private StaffImportController Controller()
        {
            return new StaffImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheStaffRight()
        {
            Assert.NotNull(typeof(StaffImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Staff, typeof(StaffImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffImportController), nameof(StaffImportController.GetStaffTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffImportController), nameof(StaffImportController.ValidateStaffImport)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffImportController), nameof(StaffImportController.CommitStaffImport)));
        }

        [Theory]
        [InlineData(nameof(StaffImportController.ValidateStaffImport))]
        [InlineData(nameof(StaffImportController.CommitStaffImport))]
        public void UploadActions_ReadTheirBodyAsAForm(string action)
        {
            var parameter = typeof(StaffImportController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Request_DoesNotCarryADioceseOrAnAuditValue()
        {
            string[] names = [.. typeof(StaffImportDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["File"], names);
        }

        [Fact]
        public void CommitRequest_CarriesOnlyTheFileAndTheTwoPasswordFields()
        {
            string[] names = [.. typeof(StaffImportCommitDTO).GetProperties().Select(property => property.Name).Order()];

            Assert.Equal(["ConfirmPassword", "DefaultPassword", "File"], names);
        }

        [Fact]
        public async Task GetStaffTemplate_ServiceReturnsAFile_ReturnsTheWorkbookFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = StaffImportLimits.ContentType, FileName = StaffImportLimits.TemplateFileName } };

            var result = await Controller().GetStaffTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(StaffImportLimits.ContentType, file.ContentType);
            Assert.Equal(StaffImportLimits.TemplateFileName, file.FileDownloadName);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IStaffImportService.GetImportTemplateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetStaffTemplate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().GetStaffTemplate();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ValidateStaffImport_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new StaffImportDTO();

            var result = await Controller().ValidateStaffImport(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.ValidateImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ValidateStaffImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ValidateStaffImport(new StaffImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CommitStaffImport_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DioceseMessages.ImportSaved, ResultData = new StaffImportCommitResult { ImportedRows = 3 } };
            var input = new StaffImportCommitDTO();

            var result = await Controller().CommitStaffImport(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.CommitImportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CommitStaffImport_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().CommitStaffImport(new StaffImportCommitDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
