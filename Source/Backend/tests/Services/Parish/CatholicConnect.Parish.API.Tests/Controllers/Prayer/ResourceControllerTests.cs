namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="ResourceController"/>: protected by the token and the Prayer Wall feature (131), the resources GET that calls the service once and maps its status, and the file GET that answers the file inline or the 404 envelope.
    /// </summary>
    public class ResourceControllerTests
    {
        private readonly FakePrayerDayServices _service = new();

        /// <summary>The controller requires a token and the Prayer Wall feature and declares GetResources and GetResourceFile as authenticated GETs.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresItsGets()
        {
            var controller = typeof(ResourceController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(ResourceController.GetResources), nameof(ResourceController.GetResourceFile)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ResourceController.GetResources)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ResourceController.GetResourceFile)));
            Assert.Empty(controller.GetMethod(nameof(ResourceController.GetResources))!.GetParameters());
            Assert.NotNull(controller.GetMethod(nameof(ResourceController.GetResourceFile))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>The file read answers the file itself, inline, with its content type and nosniff.</summary>
        /// <param name="contentType">The content type the service answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ParishFilePaths.PdfContentType)]
        [InlineData(ParishFilePaths.PngContentType)]
        [InlineData(ParishFilePaths.JpegContentType)]
        public async Task GetResourceFile_ServiceReturnsAFile_ReturnsItInline(string contentType)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = contentType } };
            var controller = new ResourceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetResourceFile(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([1, 2, 3], file.FileContents);
            Assert.True(string.IsNullOrEmpty(file.FileDownloadName));
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal([nameof(IResourceService.GetResourceFileAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        /// <summary>A missing file answers the 404 envelope, not a file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResourceFile_NotFound_Answers404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.CatholicResourceFileNotFound };
            var controller = new ResourceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetResourceFile(7);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        /// <summary>The action calls the service once and answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetResources_CallsTheServiceAndReturns200()
        {
            var controller = new ResourceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.GetResources();

            Assert.Equal([nameof(IResourceService.GetResourcesAsync)], _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
