namespace CatholicConnect.Donor.Application.Tests.Services.EventSetting
{
    /// <summary>
    /// Tests of EventSettingService: the upcoming and settings pages, every outcome of the save (Done 200 "Updated successfully.", NotFound 404
    /// with nothing saved, an unknown code 500 "Failed to save record.") and a 500 for every failure.
    /// </summary>
    public class EventSettingServiceTests
    {
        private readonly FakeEventSettingRepository _repository = new();

        /// <summary>Builds the service as Admin 1395 of organisation 1040.</summary>
        /// <returns>The service.</returns>
        private EventSettingService Service()
        {
            return new EventSettingService(_repository, new UserContextData { UserId = 1395, OrganizationId = 1040, RoleId = 2 }, NullLogger<EventSettingService>.Instance);
        }

        /// <summary>A save of event 27 hidden with its own survey.</summary>
        /// <returns>The input.</returns>
        private static EventSettingSaveDTO Save()
        {
            return new EventSettingSaveDTO { Settings = [new EventSettingLineDTO { EventId = 27, IsShowRaised = false, IsEventSurvey = true }] };
        }

        /// <summary>The upcoming page is answered 200 as read.</summary>
        [Fact]
        public async Task GetUpcomingAsync_ReturnsThePage()
        {
            _repository.Upcoming = new PagedResult<UpcomingEventResult> { Items = [new UpcomingEventResult { EventId = 27, GoalAmount = 1000m, RaisedAmount = 25m }], TotalCount = 1 };
            var query = new UpcomingEventQueryDTO();

            var result = await Service().GetUpcomingAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Upcoming, result.ResultData);
            Assert.Same(query, _repository.LastInput);
        }

        /// <summary>The settings page is answered 200 as read.</summary>
        [Fact]
        public async Task GetSettingsAsync_ReturnsThePage()
        {
            _repository.Settings = new PagedResult<EventSettingResult> { Items = [new EventSettingResult { EventId = 27, IsShowRaised = true }], TotalCount = 1 };

            var result = await Service().GetSettingsAsync(new EventSettingQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Settings, result.ResultData);
        }

        /// <summary>A failed read of either list is a 500.</summary>
        [Fact]
        public async Task Lists_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var upcoming = await Service().GetUpcomingAsync(new UpcomingEventQueryDTO());
            var settings = await Service().GetSettingsAsync(new EventSettingQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, upcoming.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, upcoming.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, settings.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, settings.StatusMessage);
        }

        /// <summary>Every outcome of the save maps to its status and message; only Done returns the row.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        /// <param name="hasData">Whether the row is returned.</param>
        [Theory]
        [InlineData((int)DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully, true)]
        [InlineData((int)DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound, false)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed, false)]
        public async Task SaveSettingsAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message, bool hasData)
        {
            _repository.Outcome = outcome;
            var input = Save();

            var result = await Service().SaveSettingsAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(hasData, result.ResultData is EventSettingSaveResult);
            Assert.Same(input, _repository.LastInput);
        }

        /// <summary>A failed save is a 500.</summary>
        [Fact]
        public async Task SaveSettingsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveSettingsAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
