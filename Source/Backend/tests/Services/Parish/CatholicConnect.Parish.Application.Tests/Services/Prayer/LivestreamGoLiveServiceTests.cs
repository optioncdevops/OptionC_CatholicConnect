namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamGoLiveService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the mapping of the outcomes of its methods.
    /// </summary>
    public class LivestreamGoLiveServiceTests
    {
        private readonly FakeGatheringRepository _repository = new();
        private readonly RecordingLogger<LivestreamGoLiveService> _logger = new();

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private LivestreamGoLiveService Service(UserContextData? user = null)
        {
            return new LivestreamGoLiveService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Without a user the action answers UnAuthorized, and a repository failure answers InternalServerError and logs.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GoLive_WithoutAUser_Or_WhenTheRepositoryThrows_Fails()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GoLiveLivestreamAsync(1)).StatusCode);
            Assert.Empty(_repository.Calls);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GoLiveLivestreamAsync(1)).StatusCode);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The outcomes map to 200 (also when nobody opted in), 409 and 404; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GoLive_MapsTheOutcomes()
        {
            _repository.Outcome = 7;
            var notified = await Service().GoLiveLivestreamAsync(2);
            _repository.Outcome = 0;
            var nobody = await Service().GoLiveLivestreamAsync(2);
            _repository.Outcome = -1;
            var again = await Service().GoLiveLivestreamAsync(2);
            _repository.Outcome = -2;
            var gone = await Service().GoLiveLivestreamAsync(2);
            _repository.Calls.Clear();
            var none = await Service().GoLiveLivestreamAsync(0);

            Assert.Equal(ErrorCodes.Success, notified.StatusCode);
            Assert.Equal(ParishMessages.LivestreamAnnounced, notified.StatusMessage);
            Assert.Equal(7, notified.ResultData);
            Assert.Equal(ErrorCodes.Success, nobody.StatusCode);
            Assert.Equal(ErrorCodes.Conflict, again.StatusCode);
            Assert.Equal(ParishMessages.LivestreamAlreadyAnnounced, again.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.LivestreamEventNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
