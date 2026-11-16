namespace CatholicConnect.Event.API.Tests.Controllers.PhotoGallery
{
    /// <summary>
    /// Tests for <see cref="PhotoGalleryController"/>: the class needs a token and the Photo Gallery right, each action has its verb, calls its service method once
    /// with the bound arguments, maps the status of the ResultArgs to the HTTP answer and serves a file only when the service returns one.
    /// </summary>
    public class PhotoGalleryControllerTests
    {
        private readonly FakePhotoGalleryService _service = new();

        private PhotoGalleryController Controller()
        {
            return new PhotoGalleryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndThePhotoGalleryRight()
        {
            Assert.NotNull(typeof(PhotoGalleryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(PhotoGalleryController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.PhotoGallery, typeof(PhotoGalleryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PhotoGalleryController), nameof(PhotoGalleryController.GetPhotos)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PhotoGalleryController), nameof(PhotoGalleryController.GetPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PhotoGalleryController), nameof(PhotoGalleryController.UploadPhotos)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PhotoGalleryController), nameof(PhotoGalleryController.DeletePhoto)));
        }

        [Fact]
        public async Task GetPhotos_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetPhotos(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPhotoGalleryService.GetPhotoListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetPhotos_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPhotos(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetPhoto_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/jpeg" } };

            var result = await Controller().GetPhoto(3, 5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal([nameof(IPhotoGalleryService.GetPhotoAsync)], _service.Calls);
            Assert.Equal((3, 5), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPhoto(3, 5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadPhotos_ServiceCreates_Returns201AndPassesTheFiles()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new EventPhotosDTO();

            var result = await Controller().UploadPhotos(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPhotoGalleryService.UploadPhotosAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UploadPhotos_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.PhotoLimit };

            var result = await Controller().UploadPhotos(3, new EventPhotosDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeletePhoto_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeletePhoto(3, 5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPhotoGalleryService.DeletePhotoAsync)], _service.Calls);
            Assert.Equal((3, 5), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeletePhoto_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.PhotoGalleryDisabled };

            var result = await Controller().DeletePhoto(3, 5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
