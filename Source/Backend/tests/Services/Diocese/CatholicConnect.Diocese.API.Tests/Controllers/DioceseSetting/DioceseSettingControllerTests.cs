namespace CatholicConnect.Diocese.API.Tests.Controllers.DioceseSetting
{
    /// <summary>
    /// Tests for <see cref="DioceseSettingController"/>: the class is protected by the token and the GeneralSettings right, each action has its verb, the
    /// upload reads a form, each action calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and
    /// the banner action answers the file itself.
    /// </summary>
    public class DioceseSettingControllerTests
    {
        private readonly FakeDioceseSettingService _service = new();

        private DioceseSettingController Controller()
        {
            return new DioceseSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheGeneralSettingsRight()
        {
            Assert.NotNull(typeof(DioceseSettingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.GeneralSettings, typeof(DioceseSettingController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.GetSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.GetBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.GetLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.GetSignature)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.SaveLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.SaveSignature)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.SaveBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.SaveSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.DeleteBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.DeleteLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DioceseSettingController), nameof(DioceseSettingController.DeleteSignature)));
        }

        [Fact]
        public void SaveBanner_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(DioceseSettingController).GetMethod(nameof(DioceseSettingController.SaveBanner))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Requests_DoNotCarryADioceseOrAnAuditValue()
        {
            foreach (var type in new[] { typeof(DioceseSettingDTO), typeof(DioceseBannerDTO), typeof(DioceseLogoDTO), typeof(DioceseSignatureDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("StoredFileName", names);
            }
        }

        [Fact]
        public async Task GetSetting_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetSetting();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.GetSettingAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetSetting_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSetting();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetBanner_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetBanner(5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBanner(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveBanner_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new DioceseBannerDTO();

            var result = await Controller().SaveBanner(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.AddBannerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveBanner_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveBanner(new DioceseBannerDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSetting_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new DioceseSettingDTO { IsAutoCode = true, VicariatePrefix = "VIC" };

            var result = await Controller().SaveSetting(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.SaveSettingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSetting_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveSetting(new DioceseSettingDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteBanner_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteBanner(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.DeleteBannerAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteBanner_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteBanner(7);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteLogo_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await Controller().DeleteLogo();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.DeleteLogoAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteLogo_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteLogo();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteSignature_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await Controller().DeleteSignature();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.DeleteSignatureAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteSignature_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteSignature();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(DioceseSettingController.SaveLogo))]
        [InlineData(nameof(DioceseSettingController.SaveSignature))]
        public void ImageActions_ReadTheirBodyAsAForm(string action)
        {
            var parameter = typeof(DioceseSettingController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetLogo_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [4, 5, 6];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetLogo();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IDioceseSettingService.GetLogoAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetLogo();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSignature_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [7, 8, 9];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetSignature();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(IDioceseSettingService.GetSignatureAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveLogo_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new DioceseLogoDTO();

            var result = await Controller().SaveLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.SaveLogoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveLogo_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveLogo(new DioceseLogoDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSignature_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new DioceseSignatureDTO();

            var result = await Controller().SaveSignature(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseSettingService.SaveSignatureAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSignature_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveSignature(new DioceseSignatureDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
