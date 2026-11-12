namespace CatholicConnect.Parish.API.Tests.Controllers.ParishSetting
{
    /// <summary>
    /// Tests for <see cref="ParishSettingController"/>: the class is protected by the token and the GeneralSettings right, each action has its verb, the
    /// upload reads a form, each action calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and
    /// the banner action answers the file itself.
    /// </summary>
    public class ParishSettingControllerTests
    {
        private readonly FakeParishSettingService _service = new();

        private ParishSettingController Controller()
        {
            return new ParishSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheGeneralSettingsRight()
        {
            Assert.NotNull(typeof(ParishSettingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.GeneralSettings, typeof(ParishSettingController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishSettingController), nameof(ParishSettingController.GetSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishSettingController), nameof(ParishSettingController.GetBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishSettingController), nameof(ParishSettingController.SaveBanner)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ParishSettingController), nameof(ParishSettingController.SaveSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ParishSettingController), nameof(ParishSettingController.DeleteBanner)));
        }

        [Fact]
        public void SaveBanner_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ParishSettingController).GetMethod(nameof(ParishSettingController.SaveBanner))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            foreach (var type in new[] { typeof(ParishSettingDTO), typeof(BannerDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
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
            Assert.Equal([nameof(IParishSettingService.GetSettingAsync)], _service.Calls);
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
            var input = new BannerDTO();

            var result = await Controller().SaveBanner(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishSettingService.AddBannerAsync)], _service.Calls);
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

            var result = await Controller().SaveBanner(new BannerDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSetting_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishSettingDTO { IsAutomaticCode = true, FamilyCodePrefix = "SM/FC/" };

            var result = await Controller().SaveSetting(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishSettingService.SaveSettingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSetting_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveSetting(new ParishSettingDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteBanner_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteBanner(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishSettingService.DeleteBannerAsync)], _service.Calls);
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
    }
}
