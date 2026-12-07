namespace CatholicConnect.Institution.API.Tests.Controllers.InstitutionDocument
{
    /// <summary>
    /// Tests for <see cref="InstitutionDocumentController"/> (Documents, IN3): authorized, guarded by the Documents right, the verbs and bodies, each action calls its service
    /// method once and maps the status, and the download answers the file with its name.
    /// </summary>
    public class InstitutionDocumentControllerTests
    {
        private readonly FakeInstitutionDocumentService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByDocuments()
        {
            var type = typeof(InstitutionDocumentController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Documents, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionDocumentController.GetDocuments)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionDocumentController.GetDocumentById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionDocumentController.GetDocumentTypes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionDocumentController.GetDocumentFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(InstitutionDocumentController.SaveDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionDocumentController.UpdateDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(InstitutionDocumentController.DeleteDocument)));
            Assert.NotNull(type.GetMethod(nameof(InstitutionDocumentController.SaveDocument))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionDocumentController.UpdateDocument))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task GetDocuments_PassesTheQuery()
        {
            var query = new InstitutionDocumentQueryDTO { DocumentTypeId = 4 };

            var result = await ActionResults.WithContext(new InstitutionDocumentController(_service)).GetDocuments(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetDocumentByIdAndTypes_CallTheirServiceMethods()
        {
            var controller = ActionResults.WithContext(new InstitutionDocumentController(_service));

            await controller.GetDocumentById(7);
            await controller.GetDocumentTypes();

            Assert.Equal([nameof(IInstitutionDocumentService.GetByIdAsync), nameof(IInstitutionDocumentService.GetTypesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDocumentFile_File_AnswersTheFileWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "charter.pdf" } };

            var result = await ActionResults.WithContext(new InstitutionDocumentController(_service)).GetDocumentFile(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("charter.pdf", file.FileDownloadName);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetDocumentFile_OtherInstitution_ReturnsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await ActionResults.WithContext(new InstitutionDocumentController(_service)).GetDocumentFile(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveDocument_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new InstitutionDocumentDTO { DocumentTypeId = 1, Title = "Charter" };

            var result = await ActionResults.WithContext(new InstitutionDocumentController(_service)).SaveDocument(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateAndDelete_MapTheStatus()
        {
            var controller = ActionResults.WithContext(new InstitutionDocumentController(_service));

            var updated = await controller.UpdateDocument(new InstitutionDocumentUpdateDTO { Id = 7, DocumentTypeId = 1, Title = "Charter" });
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var deleted = await controller.DeleteDocument(99);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(updated));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(deleted));
        }
    }
}
