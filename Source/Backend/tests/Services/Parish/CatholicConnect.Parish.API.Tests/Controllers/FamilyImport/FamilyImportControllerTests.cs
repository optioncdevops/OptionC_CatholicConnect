namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyImport
{
    /// <summary>
    /// Tests for <see cref="FamilyImportController"/>: the class is protected by the token and the Families feature (5), the upload reads a form and the confirm a
    /// JSON body, the template answers with the workbook file, each action calls its service method once with the request value and maps the status to the answer.
    /// </summary>
    public class FamilyImportControllerTests
    {
        private readonly FakeFamilyImportService _service = new();

        private FamilyImportController Controller()
        {
            return new FamilyImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyImportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.GetFamilyTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.GetFamilyImport)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.GetFamilyImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.GetMemberImportRows)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.UploadFamilyFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.ConfirmFamilyImport)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(FamilyImportController), nameof(FamilyImportController.DiscardFamilyImport)));
        }

        [Fact]
        public void Upload_ReadsAFormAndConfirm_ReadsAJsonBody()
        {
            Assert.NotNull(typeof(FamilyImportController).GetMethod(nameof(FamilyImportController.UploadFamilyFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(FamilyImportController).GetMethod(nameof(FamilyImportController.ConfirmFamilyImport))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetFamilyTemplate_ServiceReturnsAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Controller().GetFamilyTemplate();

            Assert.Equal(ExcelWorkbookHelper.ContentType, Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Equal([nameof(IFamilyImportService.GetTemplateAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetFamilyImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetFamilyImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyImportService.GetSummaryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetFamilyImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO();

            await Controller().GetFamilyImportRows(query);

            Assert.Equal([nameof(IFamilyImportService.GetFamilyRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMemberImportRows_ServiceSucceeds_PassesTheQuery()
        {
            var query = new ImportRowQueryDTO { HasErrors = false };

            await Controller().GetMemberImportRows(query);

            Assert.Equal([nameof(IFamilyImportService.GetMemberRowsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task UploadFamilyFile_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new ImportFileDTO();

            var result = await Controller().UploadFamilyFile(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ConfirmFamilyImport_EveryRowFails_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ImportNothingValid };

            var result = await Controller().ConfirmFamilyImport(new ImportConfirmDTO { BatchId = 2 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyImportService.ConfirmAsync)], _service.Calls);
        }

        [Fact]
        public async Task DiscardFamilyImport_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DiscardFamilyImport();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyImportService.DiscardAsync)], _service.Calls);
        }
    }
}
