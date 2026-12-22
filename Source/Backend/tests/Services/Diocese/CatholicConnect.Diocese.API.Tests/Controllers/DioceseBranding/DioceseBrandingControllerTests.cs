namespace CatholicConnect.Diocese.API.Tests.Controllers.DioceseBranding
{
    /// <summary>
    /// Tests for <see cref="DioceseBrandingController"/>: the class needs a token but no menu right (every user of the diocese sees the header and the
    /// dashboard), both actions are GETs, the branding action calls the service once and maps its status, and the banner action passes the id and answers the
    /// file itself.
    /// </summary>
    public class DioceseBrandingControllerTests
    {
        private readonly FakeDioceseSettingService _service = new();

        private DioceseBrandingController Controller()
        {
            return new DioceseBrandingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenButNoMenuRight()
        {
            Assert.NotNull(typeof(DioceseBrandingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DioceseBrandingController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_AreReadOnly()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseBrandingController), nameof(DioceseBrandingController.GetBranding)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseBrandingController), nameof(DioceseBrandingController.GetBanner)));
            Assert.Equal(2, typeof(DioceseBrandingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        [Fact]
        public async Task GetBranding_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetBranding();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.GetBrandingAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetBranding_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBranding();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetBanner_ServiceReturnsAFile_ReturnsTheImageFileAndPassesTheId()
        {
            byte[] content = [7, 8, 9];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetBanner(5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IDioceseSettingService.GetBannerAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBanner(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
