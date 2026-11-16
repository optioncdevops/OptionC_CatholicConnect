namespace CatholicConnect.Parish.API.Tests.Controllers.ConfirmationImport
{
    /// <summary>
    /// Tests for <see cref="ConfirmationImportController"/>: the class is protected by the token and the Confirmation feature (11), the upload reads a form and the confirm a JSON
    /// body, the template answers with the workbook file, each action calls the shared import service once with the Confirmation kind and the request value and maps the
    /// status to the answer.
    /// </summary>
    public class ConfirmationImportControllerTests
    {
        private readonly FakeSacramentImportService _service = new();

        private ConfirmationImportController Controller()
        {
            return new ConfirmationImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheConfirmationFeature()
        {
            Assert.NotNull(typeof(ConfirmationImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Confirmation, typeof(ConfirmationImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.GetConfirmationImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.UploadConfirmationFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.ConfirmConfirmationImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ConfirmationImportController), nameof(ConfirmationImportController.DiscardConfirmationImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(ConfirmationImportController).GetMethod(nameof(ConfirmationImportController.UploadConfirmationFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(ConfirmationImportController).GetMethod(nameof(ConfirmationImportController.ConfirmConfirmationImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetConfirmationTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetConfirmationTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([nameof(ISacramentImportService.GetTemplateAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }

        [Fact]
        public async Task GetConfirmationTemplate_ServiceFails_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetConfirmationTemplate();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetConfirmationImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetConfirmationImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetSummaryAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }

        [Fact]
        public async Task GetConfirmationImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Controller().GetConfirmationImportRows(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }

        [Fact]
        public async Task UploadConfirmationFile_ServiceRefusesTheFile_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportTemplateMismatch };
            var input = new ImportFileDTO();

            var result = await Controller().UploadConfirmationFile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }

        [Fact]
        public async Task ConfirmConfirmationImport_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ImportNotPending };
            var input = new ImportConfirmDTO { BatchId = 4 };

            var result = await Controller().ConfirmConfirmationImport(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.ConfirmAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }

        [Fact]
        public async Task DiscardConfirmationImport_NothingPending_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DiscardConfirmationImport();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.DiscardAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Confirmation, _service.Kind);
        }
    }
}
