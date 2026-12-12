namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamReminderService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the mapping of the outcomes of its methods.
    /// </summary>
    public class LivestreamReminderServiceTests
    {
        private readonly FakeGatheringRepository _repository = new();
        private readonly RecordingLogger<LivestreamReminderService> _logger = new();

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private LivestreamReminderService Service(UserContextData? user = null)
        {
            return new LivestreamReminderService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Without a user both methods answer UnAuthorized, and a repository failure answers InternalServerError and logs.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_WithoutAUser_Or_WhenTheRepositoryThrows_Fail()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetLivestreamReminderAsync()).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).SaveLivestreamReminderAsync(new LivestreamReminderDTO())).StatusCode);
            Assert.Empty(_repository.Calls);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetLivestreamReminderAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveLivestreamReminderAsync(new LivestreamReminderDTO())).StatusCode);
            Assert.Equal(2, _logger.Entries.Count);
        }

        /// <summary>The get maps a Result of 1 to on and anything else to off.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_MapsTheResultToTheFlag()
        {
            var on = await Service().GetLivestreamReminderAsync();
            _repository.Outcome = 0;
            var off = await Service().GetLivestreamReminderAsync();

            Assert.True(Assert.IsType<LivestreamReminderResult>(on.ResultData).IsOn);
            Assert.False(Assert.IsType<LivestreamReminderResult>(off.ResultData).IsOn);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, on.StatusMessage);
        }

        /// <summary>The save answers 200 with the saved message and the chosen flag.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AnswersTheSavedFlag()
        {
            var on = await Service().SaveLivestreamReminderAsync(new LivestreamReminderDTO { IsOn = true });
            var off = await Service().SaveLivestreamReminderAsync(new LivestreamReminderDTO { IsOn = false });

            Assert.Equal(ErrorCodes.Success, on.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, on.StatusMessage);
            Assert.True(Assert.IsType<LivestreamReminderResult>(on.ResultData).IsOn);
            Assert.False(Assert.IsType<LivestreamReminderResult>(off.ResultData).IsOn);
        }
    }
}
