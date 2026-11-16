namespace CatholicConnect.Parish.API.Tests.Controllers.BaptismImport
{
    /// <summary>
    /// Tests for <see cref="BaptismImportController"/>: the class is protected by the token and the Baptism feature (9), the upload reads a form and the confirm a JSON
    /// body, the template answers with the workbook file, each action calls the shared import service once with the Baptism kind and the request value and maps the
    /// status to the answer.
    /// </summary>
    public class BaptismImportControllerTests
    {
        private readonly FakeSacramentImportService _service = new();

        private BaptismImportController Controller()
        {
            return new BaptismImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheBaptismFeature()
        {
            Assert.NotNull(typeof(BaptismImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Baptism, typeof(BaptismImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.GetBaptismImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.UploadBaptismFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.ConfirmBaptismImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(BaptismImportController), nameof(BaptismImportController.DiscardBaptismImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(BaptismImportController).GetMethod(nameof(BaptismImportController.UploadBaptismFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(BaptismImportController).GetMethod(nameof(BaptismImportController.ConfirmBaptismImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetBaptismTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetBaptismTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([nameof(ISacramentImportService.GetTemplateAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }

        [Fact]
        public async Task GetBaptismTemplate_ServiceFails_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetBaptismTemplate();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetBaptismImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetBaptismImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetSummaryAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }

        [Fact]
        public async Task GetBaptismImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Controller().GetBaptismImportRows(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.GetRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }

        [Fact]
        public async Task UploadBaptismFile_ServiceRefusesTheFile_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportTemplateMismatch };
            var input = new ImportFileDTO();

            var result = await Controller().UploadBaptismFile(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }

        [Fact]
        public async Task ConfirmBaptismImport_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ImportNotPending };
            var input = new ImportConfirmDTO { BatchId = 4 };

            var result = await Controller().ConfirmBaptismImport(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.ConfirmAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }

        [Fact]
        public async Task DiscardBaptismImport_NothingPending_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DiscardBaptismImport();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentImportService.DiscardAsync)], _service.Calls);
            Assert.Equal(SacramentImportKind.Baptism, _service.Kind);
        }
    }
}
