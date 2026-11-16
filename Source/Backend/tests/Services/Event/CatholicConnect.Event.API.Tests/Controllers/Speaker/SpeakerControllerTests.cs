namespace CatholicConnect.Event.API.Tests.Controllers.Speaker
{
    /// <summary>
    /// Tests for <see cref="SpeakerController"/>: the class needs a token and the Speakers right, each action has its verb, calls its service method once with the
    /// bound arguments, maps the status of the ResultArgs to the HTTP answer and serves a file only when the service returns one; no DTO carries the parish or an
    /// audit field.
    /// </summary>
    public class SpeakerControllerTests
    {
        private readonly FakeSpeakerService _service = new();

        private SpeakerController Controller()
        {
            return new SpeakerController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSpeakersRight()
        {
            Assert.NotNull(typeof(SpeakerController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SpeakerController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Speakers, typeof(SpeakerController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SpeakerController), nameof(SpeakerController.GetSpeakers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SpeakerController), nameof(SpeakerController.GetSpeakerById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SpeakerController), nameof(SpeakerController.GetExistingUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SpeakerController), nameof(SpeakerController.GetSpeakerLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SpeakerController), nameof(SpeakerController.SaveSpeaker)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SpeakerController), nameof(SpeakerController.UploadSpeakerLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SpeakerController), nameof(SpeakerController.UpdateSpeaker)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SpeakerController), nameof(SpeakerController.DeleteSpeaker)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SpeakerController), nameof(SpeakerController.DeleteSpeakerLogo)));
        }

        [Fact]
        public void Dtos_CarryNoParishAndNoAuditField()
        {
            foreach (var type in new[] { typeof(SpeakerDTO), typeof(EventContentQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetSpeakers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetSpeakers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.GetSpeakerListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSpeakers_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSpeakers(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSpeakerById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetSpeakerById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.GetSpeakerByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetExistingUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3, Search = "An" };

            var result = await Controller().GetExistingUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.GetExistingUserListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSpeakerLogo_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Controller().GetSpeakerLogo(3, 4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(ISpeakerService.GetSpeakerLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetSpeakerLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSpeakerLogo(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSpeaker_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new SpeakerDTO { FirstName = "Ann" };

            var result = await Controller().SaveSpeaker(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.AddSpeakerAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSpeaker_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SpeakerExists };

            var result = await Controller().SaveSpeaker(3, new SpeakerDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadSpeakerLogo_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new EventLogoDTO();

            var result = await Controller().UploadSpeakerLogo(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.UploadSpeakerLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateSpeaker_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new SpeakerDTO { UserId = 8 };

            var result = await Controller().UpdateSpeaker(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.UpdateSpeakerAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateSpeaker_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().UpdateSpeaker(3, 4, new SpeakerDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteSpeaker_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteSpeaker(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.DeleteSpeakerAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteSpeakerLogo_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteSpeakerLogo(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISpeakerService.DeleteSpeakerLogoAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteSpeakerLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteSpeakerLogo(3, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
