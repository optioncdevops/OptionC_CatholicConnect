namespace CatholicConnect.Event.API.Tests.Controllers.EventFile
{
    /// <summary>
    /// Tests for <see cref="EventFileController"/>: the class needs a token and the Events right, each action has its verb, calls its service method once with
    /// the bound arguments, maps the status of the ResultArgs to the HTTP answer and serves a file only when the service returns one.
    /// </summary>
    public class EventFileControllerTests
    {
        private readonly FakeEventFileService _service = new();

        private EventFileController Controller()
        {
            return new EventFileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEventsRight()
        {
            Assert.NotNull(typeof(EventFileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(EventFileController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Events, typeof(EventFileController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventFileController), nameof(EventFileController.GetEventImage)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventFileController), nameof(EventFileController.GetOrganizerLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EventFileController), nameof(EventFileController.UploadEventImages)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EventFileController), nameof(EventFileController.UploadOrganizerLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(EventFileController), nameof(EventFileController.DeleteEventImage)));
        }

        [Fact]
        public async Task GetEventImage_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "image/png" } };

            var result = await Controller().GetEventImage(3, 4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(IEventFileService.GetEventImageAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastImageId));
        }

        [Fact]
        public async Task GetEventImage_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventImage(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetOrganizerLogo_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/jpeg" } };

            var result = await Controller().GetOrganizerLogo(8);

            Assert.IsType<FileContentResult>(result);
            Assert.Equal([nameof(IEventFileService.GetOrganizerLogoAsync)], _service.Calls);
            Assert.Equal(8, _service.LastEventId);
        }

        [Fact]
        public async Task UploadEventImages_ServiceCreates_Returns201AndPassesTheFiles()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new EventImagesDTO();

            var result = await Controller().UploadEventImages(5, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventFileService.UploadEventImagesAsync)], _service.Calls);
            Assert.Equal(5, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UploadEventImages_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.EventImageLimit };

            var result = await Controller().UploadEventImages(5, new EventImagesDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadOrganizerLogo_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new EventLogoDTO();

            var result = await Controller().UploadOrganizerLogo(6, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventFileService.UploadOrganizerLogoAsync)], _service.Calls);
            Assert.Equal(6, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteEventImage_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteEventImage(2, 9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventFileService.DeleteEventImageAsync)], _service.Calls);
            Assert.Equal((2, 9), (_service.LastEventId, _service.LastImageId));
        }
    }
}
