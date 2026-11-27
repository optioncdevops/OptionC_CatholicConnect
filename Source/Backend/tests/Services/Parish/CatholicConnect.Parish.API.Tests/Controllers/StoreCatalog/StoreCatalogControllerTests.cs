namespace CatholicConnect.Parish.API.Tests.Controllers.StoreCatalog
{
    /// <summary>
    /// Tests for <see cref="StoreCatalogController"/>: the class is protected by the token and the Virtual Store feature (117) with Read Only enough (the Member reads it, the
    /// staff right is not required), every action is a GET that reads the query string, no request carries a parish, a user or an audit value, each action calls its service
    /// method once with the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged, and the photo read answers the image itself
    /// with nosniff.
    /// </summary>
    public class StoreCatalogControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(StoreCatalogController.GetCatalogBanner), nameof(StoreCatalogController.GetCatalogItems), nameof(StoreCatalogController.GetCatalogItem),
            nameof(StoreCatalogController.GetCatalogHighlights), nameof(StoreCatalogController.GetCatalogOptions), nameof(StoreCatalogController.GetCatalogImage)
        ];

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

        private readonly FakeStoreCatalogService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets the content types an image is served with.</summary>
        public static TheoryData<string> ContentTypes { get; } = [ParishFilePaths.JpegContentType, ParishFilePaths.PngContentType];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreCatalogController Create()
        {
            return new StoreCatalogController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Virtual Store feature, and Read Only is enough (no staff right is required).</summary>
        [Fact]
        public void Class_RequiresATokenAndTheVirtualStoreFeatureWithoutWrite()
        {
            var controller = typeof(StoreCatalogController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.VirtualStore, access.Feature);
            Assert.False(access.WriteRequired);
        }

        /// <summary>No action carries its own feature or is anonymous, each carries its name and is a GET.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_AreGetsWithTheirNamesAndUseTheClassFeature(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreCatalogController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreCatalogController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreCatalogController), action)).Name);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreCatalogController), action));
            Assert.All(typeof(StoreCatalogController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(StoreCatalogController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>The photo read takes the item and the photo, in that order; the banner, highlights and options take no value.</summary>
        [Fact]
        public void Parameters_AreTheDocumentedOnes()
        {
            Assert.Equal(["itemId", "id"], typeof(StoreCatalogController).GetMethod(nameof(StoreCatalogController.GetCatalogImage))!.GetParameters().Select(parameter => parameter.Name!));
            Assert.Empty(typeof(StoreCatalogController).GetMethod(nameof(StoreCatalogController.GetCatalogBanner))!.GetParameters());
            Assert.Empty(typeof(StoreCatalogController).GetMethod(nameof(StoreCatalogController.GetCatalogHighlights))!.GetParameters());
            Assert.Empty(typeof(StoreCatalogController).GetMethod(nameof(StoreCatalogController.GetCatalogOptions))!.GetParameters());
        }

        /// <summary>The catalogue query carries no parish, user or audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(StoreCatalogQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("PublishStatus", names);
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new StoreCatalogQueryDTO { Search = "ro", CategoryId = 5 };

            await controller.GetCatalogBanner();
            Assert.Null(_service.LastArgument);
            await controller.GetCatalogItems(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetCatalogItem(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetCatalogHighlights();
            await controller.GetCatalogOptions();
            await controller.GetCatalogImage(5, 9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(5, _service.LastItemId);

            Assert.Equal(
                [
                    nameof(IStoreCatalogService.GetCatalogBannerAsync), nameof(IStoreCatalogService.GetCatalogItemsAsync), nameof(IStoreCatalogService.GetCatalogItemAsync),
                    nameof(IStoreCatalogService.GetCatalogHighlightsAsync), nameof(IStoreCatalogService.GetCatalogOptionsAsync), nameof(IStoreCatalogService.GetCatalogImageAsync)
                ],
                _service.Calls);
        }

        /// <summary>Every action that answers the envelope maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetCatalogBanner(), await controller.GetCatalogItems(new StoreCatalogQueryDTO()), await controller.GetCatalogItem(7),
                await controller.GetCatalogHighlights(), await controller.GetCatalogOptions(), await controller.GetCatalogImage(5, 9)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The photo read answers the image itself with its content type and nosniff.</summary>
        /// <param name="contentType">The content type the service answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task GetCatalogImage_ServiceReturnsAFile_ReturnsTheImage(string contentType)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _png, ContentType = contentType } };
            var controller = Create();

            var result = await controller.GetCatalogImage(5, 9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }
    }
}
