namespace CatholicConnect.Event.API.Tests.Controllers.LiveStream
{
    /// <summary>
    /// Tests for <see cref="LiveStreamController"/>: the class needs a token and the Photo Gallery right (live streaming has none of its own), each action has its verb, calls its service method once
    /// with the bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or a provider key.
    /// </summary>
    public class LiveStreamControllerTests
    {
        private readonly FakeLiveStreamService _service = new();

        private LiveStreamController Controller()
        {
            return new LiveStreamController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndThePhotoGalleryRight()
        {
            Assert.NotNull(typeof(LiveStreamController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(LiveStreamController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.PhotoGallery, typeof(LiveStreamController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiveStreamController), nameof(LiveStreamController.GetLiveStreams)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiveStreamController), nameof(LiveStreamController.GetLiveStreamById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(LiveStreamController), nameof(LiveStreamController.SaveLiveStream)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(LiveStreamController), nameof(LiveStreamController.UpdateLiveStream)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(LiveStreamController), nameof(LiveStreamController.DeleteLiveStream)));
        }

        [Fact]
        public void Dto_CarriesNoParishNoAuditFieldAndNoProviderKey()
        {
            string[] names = [.. typeof(LiveStreamDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("ApiKey", names);
            Assert.DoesNotContain("ApiSecret", names);
            Assert.DoesNotContain("Signature", names);
        }

        [Fact]
        public async Task GetLiveStreams_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetLiveStreams(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.GetLiveStreamListAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetLiveStreams_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetLiveStreams(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetLiveStreamById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetLiveStreamById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.GetLiveStreamByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task SaveLiveStream_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new LiveStreamDTO { Title = "Mass" };

            var result = await Controller().SaveLiveStream(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.AddLiveStreamAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveLiveStream_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.LiveStreamNotOnline };

            var result = await Controller().SaveLiveStream(3, new LiveStreamDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateLiveStream_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new LiveStreamDTO { Title = "Mass" };

            var result = await Controller().UpdateLiveStream(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.UpdateLiveStreamAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteLiveStream_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteLiveStream(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.DeleteLiveStreamAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteLiveStream_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().DeleteLiveStream(3, 4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
