namespace CatholicConnect.Parish.API.Tests.Controllers.MatrimonyImport
{
    /// <summary>
    /// Tests for <see cref="MatrimonyImportController"/>: the class is protected by the token and the Matrimony feature (12), the upload reads a form and the confirm a JSON
    /// body, the template answers with the workbook file, each action calls the shared import service once with the Matrimony kind and the request value and maps the
    /// status to the answer.
    /// </summary>
    public class MatrimonyImportControllerTests
    {
        private readonly FakeSacramentImportService _service = new();

        private MatrimonyImportController Controller()
        {
            return new MatrimonyImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMatrimonyFeature()
        {
            Assert.NotNull(typeof(MatrimonyImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Matrimony, typeof(MatrimonyImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.GetMatrimonyImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.UploadMatrimonyFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.ConfirmMatrimonyImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MatrimonyImportController), nameof(MatrimonyImportController.DiscardMatrimonyImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(MatrimonyImportController).GetMethod(nameof(MatrimonyImportController.UploadMatrimonyFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(MatrimonyImportController).GetMethod(nameof(MatrimonyImportController.ConfirmMatrimonyImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetMatrimonyTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetMatrimonyTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([nameof(ISacramentImportService.GetTemplateAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }

        [Fact]
        public async Task GetMatrimonyTemplate_ServiceFails_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetMatrimonyTemplate();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMatrimonyImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMatrimonyImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetSummaryAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }

        [Fact]
        public async Task GetMatrimonyImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Controller().GetMatrimonyImportRows(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }

        [Fact]
        public async Task UploadMatrimonyFile_ServiceRefusesTheFile_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportTemplateMismatch };
            var input = new ImportFileDTO();

            var result = await Controller().UploadMatrimonyFile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }

        [Fact]
        public async Task ConfirmMatrimonyImport_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ImportNotPending };
            var input = new ImportConfirmDTO { BatchId = 4 };

            var result = await Controller().ConfirmMatrimonyImport(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.ConfirmAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }

        [Fact]
        public async Task DiscardMatrimonyImport_NothingPending_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DiscardMatrimonyImport();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.DiscardAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Matrimony, _service.Kind);
        }
    }
}
