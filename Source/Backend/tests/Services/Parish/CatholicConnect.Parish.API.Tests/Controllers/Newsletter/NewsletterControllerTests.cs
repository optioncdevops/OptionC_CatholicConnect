namespace CatholicConnect.Parish.API.Tests.Controllers.Newsletter
{
    /// <summary>
    /// Tests for <see cref="NewsletterController"/>: the class is protected by the token and the Newsletters feature (20), no action overrides it or is
    /// anonymous, each action carries its verb and action name, the saves read a multipart form and the other actions the query string, no request carries a
    /// parish, a user, a role, an audit value or a stored file name, each action calls its service method once with the request value and maps the status of
    /// the ResultArgs to the HTTP answer with the envelope unchanged (the add answers 201), and the file read answers the file itself with nosniff.
    /// </summary>
    public class NewsletterControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(NewsletterController.GetNewsletters), nameof(NewsletterController.GetNewsletter), nameof(NewsletterController.GetNewsletterFile),
            nameof(NewsletterController.SaveNewsletter), nameof(NewsletterController.UpdateNewsletter), nameof(NewsletterController.DeleteNewsletter)
        ];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];

        private readonly FakeNewsletterService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets the content types a newsletter file is served with.</summary>
        public static TheoryData<string> ContentTypes { get; } = [ParishFilePaths.PdfContentType, ParishFilePaths.JpegContentType, ParishFilePaths.PngContentType];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private NewsletterController Create()
        {
            return new NewsletterController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form with a PDF file.</summary>
        /// <returns>The form.</returns>
        private static NewsletterDTO Form()
        {
            return new NewsletterDTO { Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "bulletin.pdf") };
        }

        /// <summary>The controller requires a token and the Newsletters feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheNewslettersFeature()
        {
            var controller = typeof(NewsletterController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Newsletters, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(20, (int)ParishFeature.Newsletters);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(NewsletterController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(NewsletterController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(NewsletterController), action)).Name);
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(NewsletterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NewsletterController), nameof(NewsletterController.GetNewsletters)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NewsletterController), nameof(NewsletterController.GetNewsletter)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NewsletterController), nameof(NewsletterController.GetNewsletterFile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(NewsletterController), nameof(NewsletterController.SaveNewsletter)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NewsletterController), nameof(NewsletterController.UpdateNewsletter)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(NewsletterController), nameof(NewsletterController.DeleteNewsletter)));
        }

        /// <summary>The saves read their form, with the file, from a multipart form.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(NewsletterController.SaveNewsletter))]
        [InlineData(nameof(NewsletterController.UpdateNewsletter))]
        public void Saves_ReadTheirBodiesAsAForm(string action)
        {
            var parameter = typeof(NewsletterController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            Assert.Null(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The list, the reads and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(NewsletterController.GetNewsletters))]
        [InlineData(nameof(NewsletterController.GetNewsletter))]
        [InlineData(nameof(NewsletterController.GetNewsletterFile))]
        [InlineData(nameof(NewsletterController.DeleteNewsletter))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(NewsletterController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user, a role, an audit value or a server file value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(NewsletterBaseDTO), typeof(NewsletterDTO), typeof(NewsletterUpdateDTO), typeof(NewsletterQueryDTO)];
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
                typeof(NewsletterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>The add form carries only the shared columns and the edit form adds the identifier.</summary>
        [Fact]
        public void Forms_CarryTheSharedColumnsAndTheUpdateId()
        {
            string[] shared = [nameof(NewsletterBaseDTO.Name), nameof(NewsletterBaseDTO.DateFrom), nameof(NewsletterBaseDTO.DateTo), nameof(NewsletterBaseDTO.File)];
            string[] update = [.. shared, nameof(NewsletterUpdateDTO.Id)];

            Assert.Equal(shared.Order(), typeof(NewsletterDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(update.Order(), typeof(NewsletterUpdateDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(typeof(IFormFile), typeof(NewsletterBaseDTO).GetProperty(nameof(NewsletterBaseDTO.File))!.PropertyType);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new NewsletterQueryDTO { Search = "No", FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30), SortBy = "name" };
            var form = Form();
            var update = new NewsletterUpdateDTO { Id = 3, Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 2) };

            await controller.GetNewsletters(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetNewsletter(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetNewsletterFile(8);
            Assert.Equal(8, _service.LastArgument);
            await controller.SaveNewsletter(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateNewsletter(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteNewsletter(3);
            Assert.Equal(3, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(INewsletterService.GetNewslettersAsync), nameof(INewsletterService.GetNewsletterAsync), nameof(INewsletterService.GetNewsletterFileAsync),
                    nameof(INewsletterService.AddNewsletterAsync), nameof(INewsletterService.UpdateNewsletterAsync), nameof(INewsletterService.DeleteNewsletterAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveNewsletter_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SaveNewsletter(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            var envelope = Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Same(_service.Answer, envelope);
            Assert.Equal(4, envelope.ResultData);
            Assert.Equal("Saved Successfully.", envelope.StatusMessage);
        }

        /// <summary>Every action that answers the envelope maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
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
                await controller.GetNewsletters(new NewsletterQueryDTO()), await controller.GetNewsletter(7), await controller.SaveNewsletter(Form()),
                await controller.UpdateNewsletter(new NewsletterUpdateDTO { Id = 3 }), await controller.DeleteNewsletter(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }

        /// <summary>The file read answers the file itself with its content type and nosniff.</summary>
        /// <param name="contentType">The content type the service answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task GetNewsletterFile_ServiceReturnsAFile_ReturnsTheFile(string contentType)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _pdf, ContentType = contentType } };
            var controller = Create();

            var result = await controller.GetNewsletterFile(8);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_pdf, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(8, _service.LastArgument);
            Assert.Equal([nameof(INewsletterService.GetNewsletterFileAsync)], _service.Calls);
        }

        /// <summary>The file read answers the envelope with the mapped status when the service refuses, fails or finds nothing.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetNewsletterFile_ServiceRefuses_ReturnsTheEnvelope(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetNewsletterFile(8);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>A success without a file is answered as the envelope, never as an empty file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetNewsletterFile_SuccessWithoutAFile_ReturnsTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x" };

            var result = await Create().GetNewsletterFile(8);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
