namespace CatholicConnect.Diocese.API.Tests.Controllers.News
{
    /// <summary>
    /// Tests for <see cref="NewsController"/>: the class is protected by the token and the News feature (59), the save and update read a JSON body and the
    /// uploads a form, each action calls its shared service method once with the portal Diocese and the request values, and maps the status of the ResultArgs to the HTTP
    /// answer (a file for the banner and the file reads).
    /// </summary>
    public class NewsControllerTests
    {
        private readonly FakeNewsService _service = new();

        private NewsController Controller()
        {
            return new NewsController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            Assert.NotNull(typeof(NewsController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.News, typeof(NewsController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(59, (int)DioceseFeature.News);
            Assert.Equal(NewsLimits.DioceseNewsFeatureId, (int)DioceseFeature.News);
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndNoActionLevelFeature()
        {
            foreach (string action in new[] { nameof(NewsController.GetNewsList), nameof(NewsController.GetNewsById), nameof(NewsController.GetNewsOptions), nameof(NewsController.GetBanner), nameof(NewsController.GetFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NewsController), action));
            }

            foreach (string action in new[] { nameof(NewsController.SaveNews), nameof(NewsController.UploadBanner), nameof(NewsController.UploadFile), nameof(NewsController.ConvertEventToNews) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(NewsController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NewsController), nameof(NewsController.UpdateNews)));
            foreach (string action in new[] { nameof(NewsController.DeleteNews), nameof(NewsController.RemoveBanner), nameof(NewsController.DeleteFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(NewsController), action));
            }

            foreach (var method in typeof(NewsController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [InlineData(nameof(NewsController.SaveNews))]
        [InlineData(nameof(NewsController.UpdateNews))]
        [InlineData(nameof(NewsController.ConvertEventToNews))]
        public void SaveAndUpdate_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(NewsController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Theory]
        [InlineData(nameof(NewsController.UploadBanner))]
        [InlineData(nameof(NewsController.UploadFile))]
        public void Uploads_ReadTheirBodiesAsAForm(string action)
        {
            Assert.NotNull(typeof(NewsController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetNewsList_ServiceSucceeds_ReturnsOkAndPassesTheFeatureAndQuery()
        {
            var query = new NewsQueryDTO();

            var result = await Controller().GetNewsList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.GetListAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetNewsById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetNewsById(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.GetByIdAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
            Assert.Equal(9, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetNewsOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetNewsOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
        }

        [Fact]
        public async Task GetBanner_ServiceReturnsAFile_ReturnsTheImage()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetBanner(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(INewsService.GetBannerAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
            Assert.Equal(4, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().GetBanner(4)));
        }

        [Fact]
        public async Task GetFile_ServiceReturnsAnAttachment_ReturnsItWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "a.pdf" } };

            var result = await Controller().GetFile(4, 7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("a.pdf", file.FileDownloadName);
            Assert.Equal([nameof(INewsService.GetFileAsync)], _service.Calls);
            Assert.Equal([4, 7], _service.LastArguments);
        }

        [Fact]
        public async Task SaveNews_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new NewsDTO { Title = "T" };

            var result = await Controller().SaveNews(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.AddAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task SaveNews_ServiceRefuses_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.NewsCategoryInvalid };

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().SaveNews(new NewsDTO())));
        }

        [Fact]
        public async Task UpdateNews_ServiceAnswersNotFound_Returns404AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new NewsUpdateDTO { Id = 8 };

            var result = await Controller().UpdateNews(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.UpdateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteNews_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteNews(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.DeleteAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadBanner_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new NewsBannerUploadDTO { NewsId = 8 };

            var result = await Controller().UploadBanner(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.UploadBannerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadFile_ServiceCreatesOrRefuses_Returns201Or400()
        {
            var input = new NewsFileUploadDTO { NewsId = 8, Kind = 2 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DPCommonMessages.NewsFileUploaded, ResultData = 3 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().UploadFile(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = DPCommonMessages.NewsTooManyFiles };
            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(await Controller().UploadFile(input)));
            Assert.Equal([nameof(INewsService.UploadFileAsync), nameof(INewsService.UploadFileAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task ConvertEventToNews_MapsTheServiceStatusAndPassesThePortalAndBody(int serviceStatus, int httpStatus)
        {
            var input = new NewsConvertEventDTO { EventId = 9, CategoryId = 3 };
            _service.Answer = new ResultArgs { StatusCode = serviceStatus, StatusMessage = DPCommonMessages.NewsConvertedFromEvent, ResultData = 40 };

            var result = await Controller().ConvertEventToNews(input);

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.ConvertEventAsync)], _service.Calls);
            Assert.Equal(NewsPortal.Diocese, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task RemoveBanner_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemoveBanner(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.RemoveBannerAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteFile_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteFile(8, 2);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsService.DeleteFileAsync)], _service.Calls);
            Assert.Equal([8, 2], _service.LastArguments);
        }
    }
}