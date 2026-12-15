namespace CatholicConnect.Seminary.API.Tests.Controllers.Application
{
    /// <summary>
    /// Tests for <see cref="ApplicationController"/>: the class needs a token and the right on Admissions; Accept and Return also need the Formation Decisions group and no other action
    /// does; each action calls its service method once with the bound value, the status of the ResultArgs becomes the HTTP answer and a download answers the file.
    /// </summary>
    public class ApplicationControllerTests
    {
        private readonly FakeApplicationService _service = new();

        private ApplicationController Controller()
        {
            return new ApplicationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnAdmissions()
        {
            ControllerAccess.AssertClassAccess(typeof(ApplicationController), SeminaryFeature.Admissions);
        }

        [Theory]
        [InlineData(nameof(ApplicationController.AcceptApplication), PermissionGroup.FormationDecisions)]
        [InlineData(nameof(ApplicationController.ReturnApplication), PermissionGroup.FormationDecisions)]
        [InlineData(nameof(ApplicationController.SaveApplication), PermissionGroup.None)]
        [InlineData(nameof(ApplicationController.SaveApplicationDocument), PermissionGroup.None)]
        [InlineData(nameof(ApplicationController.UpdateChecklistItem), PermissionGroup.None)]
        [InlineData(nameof(ApplicationController.UpdateApplication), PermissionGroup.None)]
        [InlineData(nameof(ApplicationController.GetApplication), PermissionGroup.None)]
        [InlineData(nameof(ApplicationController.GetApplicationCounts), PermissionGroup.None)]
        public void Action_NeedsItsGroup(string action, PermissionGroup group)
        {
            Assert.Equal(group, ControllerAccess.GroupOf(typeof(ApplicationController), action));
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var query = new ApplicationQueryDTO();
            var duplicates = new DuplicateQueryDTO();
            var application = new ApplicationDTO();
            var document = new ApplicationDocumentDTO();
            var item = new ChecklistItemDTO();
            var edit = new ApplicationUpdateDTO();
            var accept = new AcceptApplicationDTO();
            var back = new ReturnApplicationDTO();

            await controller.GetApplications(query);
            await controller.GetApplicationCounts();
            await controller.GetApplication(4);
            await controller.GetApplicationLookups();
            await controller.GetApplicationDuplicates(duplicates);
            await controller.GetApplicationDocument(9);
            await controller.SaveApplication(application);
            await controller.SaveApplicationDocument(document);
            await controller.UpdateChecklistItem(item);
            await controller.UpdateApplication(edit);
            await controller.AcceptApplication(accept);
            await controller.ReturnApplication(back);

            Assert.Equal(
            [
                (nameof(IApplicationService.GetListAsync), (object?)query),
                (nameof(IApplicationService.GetCountsAsync), null),
                (nameof(IApplicationService.GetByIdAsync), 4),
                (nameof(IApplicationService.GetLookupsAsync), null),
                (nameof(IApplicationService.GetDuplicatesAsync), duplicates),
                (nameof(IApplicationService.GetDocumentAsync), 9),
                (nameof(IApplicationService.AddAsync), application),
                (nameof(IApplicationService.AttachDocumentAsync), document),
                (nameof(IApplicationService.UpdateItemAsync), item),
                (nameof(IApplicationService.UpdateAsync), edit),
                (nameof(IApplicationService.AcceptAsync), accept),
                (nameof(IApplicationService.ReturnAsync), back),
            ], _service.Calls);
        }

        [Fact]
        public async Task SaveApplication_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };

            var result = await Controller().SaveApplication(new ApplicationDTO());

            Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
        }

        [Fact]
        public async Task AcceptApplication_NotReady_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.ApplicationNotReady };

            var result = await Controller().AcceptApplication(new AcceptApplicationDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }

        [Fact]
        public async Task GetApplicationDocument_Allowed_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = FileSignature.PdfContentType, FileName = "letter.pdf" } };

            var result = await Controller().GetApplicationDocument(9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("letter.pdf", file.FileDownloadName);
            Assert.Equal(FileSignature.PdfContentType, file.ContentType);
        }

        [Fact]
        public async Task GetApplicationDocumentLink_Allowed_Returns200AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new DocumentLinkResult { RelativePath = "Seminary/Application/Documents/1/a.pdf", Token = "t" } };

            var result = await Controller().GetApplicationDocumentLink(9);

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Equal(("GetDocumentLinkAsync", (object?)9), _service.Calls.Single());
        }

        [Fact]
        public async Task GetApplicationDocumentLink_Confidential_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.ConfidentialRightRequired };

            var result = await Controller().GetApplicationDocumentLink(9);

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }

        [Fact]
        public async Task GetApplicationDocument_Confidential_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.ConfidentialRightRequired };

            var result = await Controller().GetApplicationDocument(9);

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }
    }
}
