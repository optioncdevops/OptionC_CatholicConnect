namespace CatholicConnect.Parish.API.Tests.Controllers.DocumentForm
{
    /// <summary>
    /// Tests for <see cref="DocumentFormController"/> (phase DC3): the class is protected by the token and the Document Library feature (320), the reads are
    /// GET actions that read the query string, the field save and the review are PUT actions with a body, the export is never cached and answers the workbook
    /// as a file, no request carries a parish or a user, each action calls its service method once with the request values and maps the status.
    /// </summary>
    public class DocumentFormControllerTests
    {
        /// <summary>The read actions of the controller.</summary>
        private static readonly string[] _reads =
        [
            nameof(DocumentFormController.GetDocumentForm), nameof(DocumentFormController.GetFormSubmissions),
            nameof(DocumentFormController.GetFormSubmission), nameof(DocumentFormController.ExportFormSubmissions)
        ];

        /// <summary>The change actions of the controller.</summary>
        private static readonly string[] _writes = [nameof(DocumentFormController.SaveDocumentForm), nameof(DocumentFormController.ReviewFormSubmission)];

        /// <summary>The fake service.</summary>
        private readonly FakeDocumentFormService _service = new();

        /// <summary>Gets the read actions.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets the change actions.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DocumentFormController Create()
        {
            return new DocumentFormController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Document Library feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDocumentLibraryFeature()
        {
            var controller = typeof(DocumentFormController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.DocumentLibrary, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>The controller declares only the four reads and the two changes.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheKnownActions()
        {
            string[] actions = [.. typeof(DocumentFormController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
        }

        /// <summary>Each read is a GET with its action name and query-string parameters.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Reads))]
        public void Reads_AreGetsWithTheirNames(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DocumentFormController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DocumentFormController), action)).Name);
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(DocumentFormController), action));
            Assert.All(typeof(DocumentFormController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>Each change is a PUT with its action name and a body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Writes))]
        public void Writes_ArePutsWithABody(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DocumentFormController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DocumentFormController), action)).Name);
            Assert.NotNull(Assert.Single(typeof(DocumentFormController).GetMethod(action)!.GetParameters()).GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The export is never cached; no other action sets a cache rule.</summary>
        [Fact]
        public void Export_IsNeverCached()
        {
            var cache = Assert.Single(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentFormController), nameof(DocumentFormController.ExportFormSubmissions)));

            Assert.True(cache.NoStore);
            Assert.Equal(ResponseCacheLocation.None, cache.Location);
            Assert.All(_reads.Concat(_writes).Where(action => action != nameof(DocumentFormController.ExportFormSubmissions)),
                action => Assert.Empty(ActionResults.AttributesOf<ResponseCacheAttribute>(typeof(DocumentFormController), action)));
        }

        /// <summary>No request carries a parish, a user, a role or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAUser()
        {
            Type[] requests = [typeof(DocumentFormDTO), typeof(DocumentFormFieldDTO), typeof(DocumentFormSubmissionQueryDTO), typeof(DocumentFormReviewDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("ReviewedBy", names);
            Assert.DoesNotContain("CreatedBy", names);
        }

        /// <summary>Each action calls its service method once with the request values and maps the status.</summary>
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
        public async Task EveryAction_PassesTheValuesAndMapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();
            var query = new DocumentFormSubmissionQueryDTO { DocumentId = 4, Search = "anna" };
            var form = new DocumentFormDTO { DocumentId = 4 };
            var review = new DocumentFormReviewDTO { Id = 8 };

            var read = await controller.GetDocumentForm(4);
            Assert.Equal(4, _service.LastArgument);
            var list = await controller.GetFormSubmissions(query);
            Assert.Same(query, _service.LastArgument);
            var one = await controller.GetFormSubmission(8);
            Assert.Equal(8, _service.LastArgument);
            var export = await controller.ExportFormSubmissions(query);
            Assert.Same(query, _service.LastArgument);
            var saved = await controller.SaveDocumentForm(form);
            Assert.Same(form, _service.LastArgument);
            var reviewed = await controller.ReviewFormSubmission(review);
            Assert.Same(review, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IDocumentFormService.GetFormAsync), nameof(IDocumentFormService.GetSubmissionsAsync), nameof(IDocumentFormService.GetSubmissionAsync),
                    nameof(IDocumentFormService.ExportSubmissionsAsync), nameof(IDocumentFormService.SaveFormAsync), nameof(IDocumentFormService.ReviewSubmissionAsync)
                ],
                _service.Calls);
            Assert.All([read, list, one, export, saved, reviewed], result => Assert.Equal(http, ActionResults.StatusOf(result)));
        }

        /// <summary>The export answers the workbook as an attachment under its file name.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_ServiceReturnsAWorkbook_ReturnsAFile()
        {
            byte[] content = [0x50, 0x4B, 0x03, 0x04];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = ExcelWorkbookHelper.ContentType, FileName = "submissions.xlsx" } };

            var file = Assert.IsType<FileContentResult>(await Create().ExportFormSubmissions(new DocumentFormSubmissionQueryDTO { DocumentId = 4 }));

            Assert.Equal("submissions.xlsx", file.FileDownloadName);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal(content, file.FileContents);
        }
    }
}
