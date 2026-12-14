namespace CatholicConnect.Parish.API.Tests.Controllers.DocumentCenter
{
    /// <summary>
    /// Tests for <see cref="DocumentCenterController"/>: the class is protected by the token and the Documents Center feature (321), its reads are GET actions
    /// that read the query string, the save (POST, body) and the unsave (DELETE, query) of the user's own list run with Read Only (ReadIsEnough), no request
    /// carries a parish or a user, each action calls its service method once with the request values and maps the status to the HTTP answer, the preview and
    /// the download are never cached, the preview answers the file inline and the download as an attachment under the original name.
    /// </summary>
    public class DocumentCenterControllerTests
    {
        /// <summary>The read actions of the controller.</summary>
        private static readonly string[] _reads =
        [
            nameof(DocumentCenterController.GetDocumentCenterSummary), nameof(DocumentCenterController.GetCenterDocuments),
            nameof(DocumentCenterController.PreviewDocument), nameof(DocumentCenterController.DownloadDocument), nameof(DocumentCenterController.GetMyDownloads),
            nameof(DocumentCenterController.GetCenterForm), nameof(DocumentCenterController.GetMyFormSubmissions)
        ];

        /// <summary>Every action of the controller.</summary>
        private static readonly string[] _actions =
            [.. _reads, nameof(DocumentCenterController.SaveCenterDocument), nameof(DocumentCenterController.UnsaveCenterDocument), nameof(DocumentCenterController.SubmitCenterForm)];

        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>The fake service.</summary>
        private readonly FakeDocumentCenterService _service = new();

        /// <summary>Gets the read actions of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _reads];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DocumentCenterController Create()
        {
            return new DocumentCenterController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Documents Center feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDocumentsCenterFeature()
        {
            var controller = typeof(DocumentCenterController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.DocumentsCenter, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(321, (int)ParishFeature.DocumentsCenter);
        }

        /// <summary>Each read is a GET with its action name, the class feature and query-string parameters.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_AreGetsWithTheirNames(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DocumentCenterController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DocumentCenterController), action)).Name);
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(DocumentCenterController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(DocumentCenterController), action));
            Assert.All(typeof(DocumentCenterController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>The controller declares only the seven reads, the save, the unsave and the form submission.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheKnownActions()
        {
            string[] actions = [.. typeof(DocumentCenterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>The save is a POST with a body and the unsave a DELETE with the query string, both on the class feature with ReadIsEnough.</summary>
        [Fact]
        public void OwnListActions_RunWithReadOnly()
        {
            var controller = typeof(DocumentCenterController);
            string save = nameof(DocumentCenterController.SaveCenterDocument);
            string unsave = nameof(DocumentCenterController.UnsaveCenterDocument);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, save));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, unsave));
            Assert.NotNull(Assert.Single(controller.GetMethod(save)!.GetParameters()).GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(Assert.Single(controller.GetMethod(unsave)!.GetParameters()).GetCustomAttribute<FromQueryAttribute>());
            foreach (string action in new[] { save, unsave })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, action)).Name);
                var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Equal(ParishFeature.DocumentsCenter, access.Feature);
                Assert.True(access.ReadIsEnough);
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>The new actions call their service methods once with the request values and map the status.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task NewActions_PassTheValuesAndMapTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();
            var query = new MyDownloadQueryDTO { Search = "form" };
            var input = new CenterDocumentSaveDTO { DocumentId = 4 };

            var downloads = await controller.GetMyDownloads(query);
            Assert.Same(query, _service.LastArgument);
            var saved = await controller.SaveCenterDocument(input);
            Assert.Same(input, _service.LastArgument);
            var removed = await controller.UnsaveCenterDocument(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal([nameof(IDocumentCenterService.GetMyDownloadsAsync), nameof(IDocumentCenterService.SaveDocumentAsync), nameof(IDocumentCenterService.UnsaveDocumentAsync)], _service.Calls);
            Assert.All([downloads, saved, removed], result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All([downloads, saved, removed], result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The preview and the download are never cached; the reads of data set no cache rule.</summary>
        [Fact]
        public void FileActions_AreNeverCached()
        {
            foreach (string action in new[] { nameof(DocumentCenterController.PreviewDocument), nameof(DocumentCenterController.DownloadDocument) })
            {
                var cache = Assert.Single(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentCenterController), action));
                Assert.True(cache.NoStore);
                Assert.Equal(ResponseCacheLocation.None, cache.Location);
            }

            Assert.Empty(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentCenterController), nameof(DocumentCenterController.GetCenterDocuments)));
        }

        /// <summary>No request carries a parish, a user or a role.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAUser()
        {
            string[] names = [.. new[] { typeof(CenterDocumentQueryDTO), typeof(CenterDocumentSaveDTO), typeof(MyDownloadQueryDTO), typeof(CenterFormSubmitDTO), typeof(CenterFormAnswerDTO), typeof(MyFormSubmissionQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.All(
                typeof(DocumentCenterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>Each action calls its service method once with the request values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new CenterDocumentQueryDTO { Search = "form", FileType = DocumentLimits.FileTypePdf, LanguageId = 3 };

            await controller.GetDocumentCenterSummary();
            Assert.Null(_service.LastArgument);
            await controller.GetCenterDocuments(query);
            Assert.Same(query, _service.LastArgument);
            await controller.PreviewDocument(5, 3);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(3, _service.LastLanguageId);
            await controller.DownloadDocument(6, null);
            Assert.Equal(6, _service.LastArgument);
            Assert.Null(_service.LastLanguageId);

            Assert.Equal(
                [
                    nameof(IDocumentCenterService.GetSummaryAsync), nameof(IDocumentCenterService.GetDocumentsAsync), nameof(IDocumentCenterService.PreviewDocumentAsync),
                    nameof(IDocumentCenterService.DownloadDocumentAsync)
                ],
                _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetDocumentCenterSummary(), await controller.GetCenterDocuments(new CenterDocumentQueryDTO()),
                await controller.PreviewDocument(5, null), await controller.DownloadDocument(5, null)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The preview answers the file inline, without a file name, with nosniff.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Preview_ServiceReturnsAFile_ReturnsItInline()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _pdf, ContentType = DocumentLimits.PdfContentType } };
            var controller = Create();

            var file = Assert.IsType<FileContentResult>(await controller.PreviewDocument(5, null));

            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal(_pdf, file.FileContents);
            Assert.True(string.IsNullOrEmpty(file.FileDownloadName));
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        /// <summary>The download answers the file as an attachment under the original name.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Download_ServiceReturnsAFile_ReturnsAnAttachment()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _pdf, ContentType = DocumentLimits.PdfContentType, FileName = "baptism.pdf" } };
            var controller = Create();

            var file = Assert.IsType<FileContentResult>(await controller.DownloadDocument(5, 1));

            Assert.Equal("baptism.pdf", file.FileDownloadName);
            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        /// <summary>The form submission is a POST with a body on the class feature with ReadIsEnough (phase DC3).</summary>
        [Fact]
        public void SubmitCenterForm_RunsWithReadOnly()
        {
            string action = nameof(DocumentCenterController.SubmitCenterForm);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DocumentCenterController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DocumentCenterController), action)).Name);
            Assert.NotNull(Assert.Single(typeof(DocumentCenterController).GetMethod(action)!.GetParameters()).GetCustomAttribute<FromBodyAttribute>());
            var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(DocumentCenterController), action));
            Assert.Equal(ParishFeature.DocumentsCenter, access.Feature);
            Assert.True(access.ReadIsEnough);
        }

        /// <summary>The Online Form actions call their service methods once with the request values and map the status (phase DC3).</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task FormActions_PassTheValuesAndMapTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();
            var query = new MyFormSubmissionQueryDTO { Search = "form" };
            var input = new CenterFormSubmitDTO { DocumentId = 4, Answers = [new CenterFormAnswerDTO { FieldId = 2, Value = "Anna" }] };

            var form = await controller.GetCenterForm(4);
            Assert.Equal(4, _service.LastArgument);
            var mine = await controller.GetMyFormSubmissions(query);
            Assert.Same(query, _service.LastArgument);
            var submitted = await controller.SubmitCenterForm(input);
            Assert.Same(input, _service.LastArgument);

            Assert.Equal([nameof(IDocumentCenterService.GetFormAsync), nameof(IDocumentCenterService.GetMyFormSubmissionsAsync), nameof(IDocumentCenterService.SubmitFormAsync)], _service.Calls);
            Assert.All([form, mine, submitted], result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All([form, mine, submitted], result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
