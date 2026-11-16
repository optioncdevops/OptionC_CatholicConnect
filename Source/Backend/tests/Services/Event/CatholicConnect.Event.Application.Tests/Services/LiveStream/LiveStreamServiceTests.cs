namespace CatholicConnect.Event.Application.Tests.Services.LiveStream
{
    /// <summary>
    /// Tests for <see cref="LiveStreamService"/>: every outcome of every method to its exact status code and message, the participant join links (only a Confirmed
    /// booking of the participant), the unauthenticated refusal and the exception path.
    /// </summary>
    public class LiveStreamServiceTests
    {
        private readonly FakeLiveStreamRepository _repository = new();

        private LiveStreamService Service(UserContextData? user = null)
        {
            return new LiveStreamService(_repository, user ?? TestUsers.SignedIn(), NullLogger<LiveStreamService>.Instance);
        }

        private static LiveStreamDTO Stream()
        {
            return new LiveStreamDTO { Title = "Mass", JoinUrl = "https://meet.example.com/1", StartDate = "2026-12-01", StartTime = "10:00", EndDate = "2026-12-01", EndTime = "11:00" };
        }

        [Fact]
        public async Task GetLiveStreamListAsync_EventOfTheParish_ReturnsTheList()
        {
            _repository.List = new LiveStreamListResult { EventName = "Retreat", IsOnline = true, Items = [new LiveStreamResult { Id = 4 }] };

            var result = await Service().GetLiveStreamListAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.List, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetLiveStreamListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.List = null;

            var result = await Service().GetLiveStreamListAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetLiveStreamListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetLiveStreamListAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetLiveStreamListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetLiveStreamListAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetLiveStreamByIdAsync_Found_ReturnsTheStream()
        {
            _repository.Row = new LiveStreamResult { Id = 4 };

            var result = await Service().GetLiveStreamByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetLiveStreamByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetLiveStreamByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetLiveStreamByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetLiveStreamByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetMyLiveStreamsAsync_ConfirmedBooking_ReturnsTheStreams()
        {
            _repository.Participant = new ParticipantLiveStreamResult { EventName = "Retreat", Items = [new LiveStreamResult { Id = 4, JoinUrl = "https://meet.example.com/1" }] };

            var result = await Service().GetMyLiveStreamsAsync(11);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Participant, result.ResultData);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetMyLiveStreamsAsync_NotAConfirmedBookingOfTheParticipant_ReturnsNotFound()
        {
            _repository.Participant = null;

            var result = await Service().GetMyLiveStreamsAsync(11);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyLiveStreamsAsync_NoParticipant_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMyLiveStreamsAsync(11);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetMyLiveStreamsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMyLiveStreamsAsync(11);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddLiveStreamAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = Stream();

            var result = await Service().AddLiveStreamAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.LiveStreamOutsideEvent)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-8, ErrorCodes.Conflict, EventMessages.LiveStreamLimit)]
        [InlineData(-27, ErrorCodes.Conflict, EventMessages.LiveStreamNotOnline)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddLiveStreamAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddLiveStreamAsync(3, Stream());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddLiveStreamAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddLiveStreamAsync(3, Stream());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddLiveStreamAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddLiveStreamAsync(3, Stream());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.LiveStreamOutsideEvent)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-27, ErrorCodes.Conflict, EventMessages.LiveStreamNotOnline)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateLiveStreamAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateLiveStreamAsync(3, 4, Stream());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateLiveStreamAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateLiveStreamAsync(3, 4, Stream());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-27, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteLiveStreamAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteLiveStreamAsync(3, 4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteLiveStreamAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteLiveStreamAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
