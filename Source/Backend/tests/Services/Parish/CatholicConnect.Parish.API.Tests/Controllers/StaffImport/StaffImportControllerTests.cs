namespace CatholicConnect.Parish.API.Tests.Controllers.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportController"/>: the class is protected by the token and the Staff feature (7), the upload reads a form and the confirm a JSON
    /// body, the template answers with the workbook file, each action calls its service method once with the request value and maps the status to the answer.
    /// </summary>
    public class StaffImportControllerTests
    {
        private readonly FakeStaffImportService _service = new();

        private StaffImportController Controller()
        {
            return new StaffImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheStaffFeature()
        {
            Assert.NotNull(typeof(StaffImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Staff, typeof(StaffImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffImportController), nameof(StaffImportController.GetStaffTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffImportController), nameof(StaffImportController.GetStaffImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffImportController), nameof(StaffImportController.GetStaffImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffImportController), nameof(StaffImportController.UploadStaffFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffImportController), nameof(StaffImportController.ConfirmStaffImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StaffImportController), nameof(StaffImportController.DiscardStaffImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(StaffImportController).GetMethod(nameof(StaffImportController.UploadStaffFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(StaffImportController).GetMethod(nameof(StaffImportController.ConfirmStaffImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetStaffTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetStaffTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([nameof(IStaffImportService.GetTemplateAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetStaffTemplate_ServiceFails_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetStaffTemplate();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetStaffImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetStaffImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.GetSummaryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetStaffImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Controller().GetStaffImportRows(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.GetRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task UploadStaffFile_ServiceRefusesTheFile_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportTemplateMismatch };
            var input = new ImportFileDTO();

            var result = await Controller().UploadStaffFile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ConfirmStaffImport_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ImportNotPending };
            var input = new ImportConfirmDTO { BatchId = 4 };

            var result = await Controller().ConfirmStaffImport(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.ConfirmAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DiscardStaffImport_NothingPending_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DiscardStaffImport();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffImportService.DiscardAsync)], _service.Calls);
        }
    }
}
