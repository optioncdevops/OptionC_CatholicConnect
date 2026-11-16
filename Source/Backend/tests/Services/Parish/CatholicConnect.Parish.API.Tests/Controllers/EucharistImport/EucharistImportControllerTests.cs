namespace CatholicConnect.Parish.API.Tests.Controllers.EucharistImport
{
    /// <summary>
    /// Tests for <see cref="EucharistImportController"/>: the class is protected by the token and the Eucharist feature (10), the upload reads a form and the confirm a JSON
    /// body, the template answers with the workbook file, each action calls the shared import service once with the Eucharist kind and the request value and maps the
    /// status to the answer.
    /// </summary>
    public class EucharistImportControllerTests
    {
        private readonly FakeSacramentImportService _service = new();

        private EucharistImportController Controller()
        {
            return new EucharistImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEucharistFeature()
        {
            Assert.NotNull(typeof(EucharistImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Eucharist, typeof(EucharistImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.GetEucharistImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.UploadEucharistFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.ConfirmEucharistImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(EucharistImportController), nameof(EucharistImportController.DiscardEucharistImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(EucharistImportController).GetMethod(nameof(EucharistImportController.UploadEucharistFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(EucharistImportController).GetMethod(nameof(EucharistImportController.ConfirmEucharistImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetEucharistTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetEucharistTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([nameof(ISacramentImportService.GetTemplateAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }

        [Fact]
        public async Task GetEucharistTemplate_ServiceFails_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetEucharistTemplate();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEucharistImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetEucharistImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetSummaryAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }

        [Fact]
        public async Task GetEucharistImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Controller().GetEucharistImportRows(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }

        [Fact]
        public async Task UploadEucharistFile_ServiceRefusesTheFile_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportTemplateMismatch };
            var input = new ImportFileDTO();

            var result = await Controller().UploadEucharistFile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }

        [Fact]
        public async Task ConfirmEucharistImport_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ImportNotPending };
            var input = new ImportConfirmDTO { BatchId = 4 };

            var result = await Controller().ConfirmEucharistImport(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.ConfirmAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }

        [Fact]
        public async Task DiscardEucharistImport_NothingPending_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DiscardEucharistImport();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.DiscardAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Eucharist, _service.Kind);
        }
    }
}
