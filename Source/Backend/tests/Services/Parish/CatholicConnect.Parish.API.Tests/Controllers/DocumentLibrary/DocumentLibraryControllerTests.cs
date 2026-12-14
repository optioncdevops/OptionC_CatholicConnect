namespace CatholicConnect.Parish.API.Tests.Controllers.DocumentLibrary
{
    /// <summary>
    /// Tests for <see cref="DocumentLibraryController"/>: the class is protected by the token and the Document Library feature (320), no action overrides it
    /// or is anonymous, each action carries its verb and action name, the document saves read a multipart form and the category saves and the status a JSON
    /// body, the other actions the query string, no request carries a parish, a user, a role, an audit value or a stored file name, each action calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged, and the file read is
    /// never cached and answers the file inline with nosniff.
    /// </summary>
    public class DocumentLibraryControllerTests
    {
        /// <summary>Every action of the controller.</summary>
        private static readonly string[] _actions =
        [
            nameof(DocumentLibraryController.GetDocumentCategories), nameof(DocumentLibraryController.GetDocumentCategory),
            nameof(DocumentLibraryController.GetDocumentCategoryOptions), nameof(DocumentLibraryController.GetLibraryDocuments),
            nameof(DocumentLibraryController.GetLibraryDocument), nameof(DocumentLibraryController.GetLibraryDocumentFile),
            nameof(DocumentLibraryController.SaveDocumentCategory), nameof(DocumentLibraryController.SaveDocument),
            nameof(DocumentLibraryController.UpdateDocumentCategory), nameof(DocumentLibraryController.UpdateDocument),
            nameof(DocumentLibraryController.SetDocumentStatus), nameof(DocumentLibraryController.DeleteDocumentCategory),
            nameof(DocumentLibraryController.DeleteDocument), nameof(DocumentLibraryController.RemoveDocumentFile),
            nameof(DocumentLibraryController.GetDocumentActivity), nameof(DocumentLibraryController.GetDocumentPortalPages),
            nameof(DocumentLibraryController.GetDocumentActivityReport), nameof(DocumentLibraryController.GetExpiringDocuments),
            nameof(DocumentLibraryController.GetDocumentFamilies), nameof(DocumentLibraryController.GetDocumentFormFields),
            nameof(DocumentLibraryController.GetPersonalisationKeys), nameof(DocumentLibraryController.SaveDocumentFieldMap)
        ];

        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>The fake service.</summary>
        private readonly FakeDocumentLibraryService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DocumentLibraryController Create()
        {
            return new DocumentLibraryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form of a View Only document with a PDF.</summary>
        /// <returns>The form.</returns>
        private static DocumentDTO Form()
        {
            return new DocumentDTO { CategoryId = 1, Title = "Baptism Form", AccessMode = DocumentLimits.AccessModeViewOnly, LanguageId = 1, File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "baptism.pdf") };
        }

        /// <summary>The controller requires a token and the Document Library feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDocumentLibraryFeature()
        {
            var controller = typeof(DocumentLibraryController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.DocumentLibrary, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(320, (int)ParishFeature.DocumentLibrary);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(DocumentLibraryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(DocumentLibraryController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DocumentLibraryController), action)).Name);
        }

        /// <summary>The controller declares exactly the eighteen actions (fourteen of DC1, four reads of DC2).</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEighteenActions()
        {
            string[] actions = [.. typeof(DocumentLibraryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DocumentLibraryController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.SaveDocumentCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.SaveDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.UpdateDocumentCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.UpdateDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.SetDocumentStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.DeleteDocumentCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.DeleteDocument)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.RemoveDocumentFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.SaveDocumentFieldMap)));
            Assert.Equal(13, _actions.Count(name => name.StartsWith("Get", StringComparison.Ordinal)));
        }

        /// <summary>The document saves read a multipart form.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DocumentLibraryController.SaveDocument))]
        [InlineData(nameof(DocumentLibraryController.UpdateDocument))]
        public void DocumentSaves_ReadAForm(string action)
        {
            var parameter = typeof(DocumentLibraryController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            Assert.Null(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The category saves and the status read a JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DocumentLibraryController.SaveDocumentCategory))]
        [InlineData(nameof(DocumentLibraryController.UpdateDocumentCategory))]
        [InlineData(nameof(DocumentLibraryController.SetDocumentStatus))]
        public void BodySaves_ReadAJsonBody(string action)
        {
            Assert.NotNull(typeof(DocumentLibraryController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the deletes read the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DocumentLibraryController.GetDocumentCategories))]
        [InlineData(nameof(DocumentLibraryController.GetDocumentCategory))]
        [InlineData(nameof(DocumentLibraryController.GetLibraryDocuments))]
        [InlineData(nameof(DocumentLibraryController.GetLibraryDocument))]
        [InlineData(nameof(DocumentLibraryController.GetLibraryDocumentFile))]
        [InlineData(nameof(DocumentLibraryController.DeleteDocumentCategory))]
        [InlineData(nameof(DocumentLibraryController.DeleteDocument))]
        [InlineData(nameof(DocumentLibraryController.RemoveDocumentFile))]
        [InlineData(nameof(DocumentLibraryController.GetDocumentActivity))]
        [InlineData(nameof(DocumentLibraryController.GetDocumentActivityReport))]
        [InlineData(nameof(DocumentLibraryController.GetExpiringDocuments))]
        public void Others_ReadTheQueryString(string action)
        {
            var parameters = typeof(DocumentLibraryController).GetMethod(action)!.GetParameters();

            Assert.NotEmpty(parameters);
            Assert.All(parameters, parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>The DC2 reads call their service methods once with the request values and map the status; the portal pages take no parameter.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Dc2Reads_PassTheValuesAndMapTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = new DocumentLibraryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var activity = new DocumentActivityQueryDTO { DocumentId = 4 };
            var report = new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30) };
            var expiring = new ExpiringDocumentQueryDTO { CategoryId = 2 };

            var first = await controller.GetDocumentActivity(activity);
            Assert.Same(activity, _service.LastArgument);
            var second = await controller.GetDocumentPortalPages();
            Assert.Null(_service.LastArgument);
            var third = await controller.GetDocumentActivityReport(report);
            Assert.Same(report, _service.LastArgument);
            var fourth = await controller.GetExpiringDocuments(expiring);
            Assert.Same(expiring, _service.LastArgument);

            Assert.Empty(typeof(DocumentLibraryController).GetMethod(nameof(DocumentLibraryController.GetDocumentPortalPages))!.GetParameters());
            Assert.Equal(
                [
                    nameof(IDocumentLibraryService.GetDocumentActivityAsync), nameof(IDocumentLibraryService.GetPortalPagesAsync),
                    nameof(IDocumentLibraryService.GetActivityReportAsync), nameof(IDocumentLibraryService.GetExpiringDocumentsAsync)
                ],
                _service.Calls);
            Assert.All([first, second, third, fourth], result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All([first, second, third, fourth], result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The file actions take the document and the file.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DocumentLibraryController.GetLibraryDocumentFile))]
        [InlineData(nameof(DocumentLibraryController.RemoveDocumentFile))]
        public void FileActions_TakeTheDocumentAndTheFile(string action)
        {
            Assert.Equal(["documentId", "fileId"], typeof(DocumentLibraryController).GetMethod(action)!.GetParameters().Select(parameter => parameter.Name!));
        }

        /// <summary>The file read is never cached; no other action sets a cache rule.</summary>
        [Fact]
        public void FileRead_IsNeverCached()
        {
            var cache = Assert.Single(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentLibraryController), nameof(DocumentLibraryController.GetLibraryDocumentFile)));

            Assert.True(cache.NoStore);
            Assert.Equal(ResponseCacheLocation.None, cache.Location);
            Assert.All(_actions.Where(action => action != nameof(DocumentLibraryController.GetLibraryDocumentFile)),
                action => Assert.Empty(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentLibraryController), action)));
        }

        /// <summary>No request carries a parish, a user, a role, an audit value or a stored file name.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests =
            [
                typeof(DocumentCategoryDTO), typeof(DocumentCategoryUpdateDTO), typeof(DocumentCategoryQueryDTO), typeof(DocumentBaseDTO), typeof(DocumentDTO),
                typeof(DocumentUpdateDTO), typeof(DocumentStatusDTO), typeof(DocumentQueryDTO), typeof(DocumentActivityQueryDTO), typeof(DocumentActivityReportQueryDTO),
                typeof(ExpiringDocumentQueryDTO), typeof(DocumentFamilyQueryDTO), typeof(DocumentFieldMapDTO), typeof(DocumentFieldMapRowDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
            Assert.DoesNotContain("ContentType", names);
            Assert.DoesNotContain("SizeBytes", names);
            Assert.All(
                typeof(DocumentLibraryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>Each action calls its service method once with the request values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var categoryQuery = new DocumentCategoryQueryDTO { Search = "Forms", IsActive = true };
            var documentQuery = new DocumentQueryDTO { CategoryId = 2, Status = DocumentLimits.StatusPublished };
            var category = new DocumentCategoryDTO { Name = "Forms" };
            var categoryUpdate = new DocumentCategoryUpdateDTO { Id = 3, Name = "Forms" };
            var form = Form();
            var update = new DocumentUpdateDTO { Id = 4, CategoryId = 1, Title = "Baptism Form", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events" };
            var status = new DocumentStatusDTO { Id = 4, Status = DocumentLimits.StatusPublished };

            await controller.GetDocumentCategories(categoryQuery);
            Assert.Same(categoryQuery, _service.LastArgument);
            await controller.GetDocumentCategory(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetDocumentCategoryOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetLibraryDocuments(documentQuery);
            Assert.Same(documentQuery, _service.LastArgument);
            await controller.GetLibraryDocument(4);
            Assert.Equal(4, _service.LastArgument);
            await controller.GetLibraryDocumentFile(4, 9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(4, _service.LastDocumentId);
            await controller.SaveDocumentCategory(category);
            Assert.Same(category, _service.LastArgument);
            await controller.SaveDocument(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateDocumentCategory(categoryUpdate);
            Assert.Same(categoryUpdate, _service.LastArgument);
            await controller.UpdateDocument(update);
            Assert.Same(update, _service.LastArgument);
            await controller.SetDocumentStatus(status);
            Assert.Same(status, _service.LastArgument);
            await controller.DeleteDocumentCategory(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.DeleteDocument(4);
            Assert.Equal(4, _service.LastArgument);
            await controller.RemoveDocumentFile(4, 10);
            Assert.Equal(10, _service.LastArgument);
            Assert.Equal(4, _service.LastDocumentId);

            Assert.Equal(
                [
                    nameof(IDocumentLibraryService.GetCategoriesAsync), nameof(IDocumentLibraryService.GetCategoryAsync), nameof(IDocumentLibraryService.GetOptionsAsync),
                    nameof(IDocumentLibraryService.GetDocumentsAsync), nameof(IDocumentLibraryService.GetDocumentAsync), nameof(IDocumentLibraryService.GetDocumentFileAsync),
                    nameof(IDocumentLibraryService.AddCategoryAsync), nameof(IDocumentLibraryService.AddDocumentAsync), nameof(IDocumentLibraryService.UpdateCategoryAsync),
                    nameof(IDocumentLibraryService.UpdateDocumentAsync), nameof(IDocumentLibraryService.SetDocumentStatusAsync), nameof(IDocumentLibraryService.DeleteCategoryAsync),
                    nameof(IDocumentLibraryService.DeleteDocumentAsync), nameof(IDocumentLibraryService.RemoveDocumentFileAsync)
                ],
                _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetDocumentCategories(new DocumentCategoryQueryDTO()), await controller.GetDocumentCategory(3), await controller.GetDocumentCategoryOptions(),
                await controller.GetLibraryDocuments(new DocumentQueryDTO()), await controller.GetLibraryDocument(4),
                await controller.SaveDocumentCategory(new DocumentCategoryDTO()), await controller.SaveDocument(Form()),
                await controller.UpdateDocumentCategory(new DocumentCategoryUpdateDTO()), await controller.UpdateDocument(new DocumentUpdateDTO()),
                await controller.SetDocumentStatus(new DocumentStatusDTO()), await controller.DeleteDocumentCategory(3), await controller.DeleteDocument(4),
                await controller.RemoveDocumentFile(4, 10)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The file read answers the file inline (no download name) with nosniff.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FileRead_ServiceReturnsAFile_ReturnsItInline()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _pdf, ContentType = DocumentLimits.PdfContentType } };
            var controller = Create();

            var file = Assert.IsType<FileContentResult>(await controller.GetLibraryDocumentFile(4, 9));

            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal(_pdf, file.FileContents);
            Assert.True(string.IsNullOrEmpty(file.FileDownloadName));
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        /// <summary>A refused file read answers the envelope.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task FileRead_ServiceRefuses_ReturnsTheEnvelope(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetLibraryDocumentFile(4, 9);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
