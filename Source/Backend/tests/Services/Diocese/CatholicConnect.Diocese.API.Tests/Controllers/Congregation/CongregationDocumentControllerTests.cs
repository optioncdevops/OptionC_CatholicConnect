namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationDocumentController"/> and <see cref="WomenCongregationDocumentController"/> over <see cref="CongregationDocumentControllerBase"/>:
    /// each class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the upload reads a multipart form, the
    /// download answers with the file itself (content type, download name, nosniff) or with the envelope on a refusal, and each action calls its shared service method
    /// once with the controller's type.
    /// </summary>
    public class CongregationDocumentControllerTests
    {
        private readonly FakeCongregationDocumentService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationDocumentController), CongregationType.Men }, { nameof(WomenCongregationDocumentController), CongregationType.Women } };

        private CongregationDocumentControllerBase Controller(string name)
        {
            CongregationDocumentControllerBase controller = name == nameof(MenCongregationDocumentController) ? new MenCongregationDocumentController(_service) : new WomenCongregationDocumentController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationDocumentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationDocumentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationDocumentController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationDocumentController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationDocumentControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndNoActionLevelFeature()
        {
            var type = typeof(CongregationDocumentControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationDocumentControllerBase.GetDocuments)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationDocumentControllerBase.GetDocumentTypeOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationDocumentControllerBase.GetDocumentFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationDocumentControllerBase.SaveDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationDocumentControllerBase.DeleteDocument)));
            Assert.NotNull(type.GetMethod(nameof(CongregationDocumentControllerBase.SaveDocument))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetDocuments_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationDocumentQueryDTO { PresenceId = 3 };

            var result = await Controller(name).GetDocuments(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationDocumentService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetDocumentTypeOptions_PassesTheType(string name, CongregationType type)
        {
            var result = await Controller(name).GetDocumentTypeOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationDocumentService.GetTypeOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetDocumentFile_File_AnswersWithTheFileItself(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/pdf", FileName = "Agreement.pdf" } };
            var controller = Controller(name);

            var result = await controller.GetDocumentFile(9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal("Agreement.pdf", file.FileDownloadName);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetDocumentFile_NotFound_AnswersWithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(nameof(WomenCongregationDocumentController)).GetDocumentFile(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveDocument_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationDocumentDTO { PresenceId = 3, DocumentTypeId = 1, Title = "Agreement" };

            var result = await Controller(name).SaveDocument(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationDocumentService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteDocument_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteDocument(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationDocumentService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(9, _service.LastArgument);
        }
    }
}
