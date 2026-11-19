namespace CatholicConnect.Event.Application.Tests.Services.EventSetting
{
    /// <summary>
    /// Tests for <see cref="EventSettingService"/>: every outcome of the get and update operations with its exact status code and message, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class EventSettingServiceTests
    {
        private readonly FakeEventSettingRepository _repository = new();

        private EventSettingService Service(UserContextData? user = null)
        {
            return new EventSettingService(_repository, user ?? TestUsers.SignedIn(), NullLogger<EventSettingService>.Instance);
        }

        [Fact]
        public async Task GetEventSettingAsync_Found_ReturnsSuccessWithTheSettings()
        {
            _repository.Row = new EventSettingResult { EventId = 4, EventName = "Fair" };

            var result = await Service().GetEventSettingAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal(4, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetEventSettingAsync_NotFoundOrOtherParish_ReturnsNotFound()
        {
            var result = await Service().GetEventSettingAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventSettingAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventSettingAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEventSettingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventSettingAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateEventSettingAsync_Done_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new EventSettingDTO { DiscountsEnabled = true };

            var result = await Service().UpdateEventSettingAsync(4, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedEventId);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventSettingsLocked)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateEventSettingAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = new EventSaveResult { Result = (int)status };

            var result = await Service().UpdateEventSettingAsync(4, new EventSettingDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateEventSettingAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateEventSettingAsync(4, new EventSettingDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateEventSettingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateEventSettingAsync(4, new EventSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
