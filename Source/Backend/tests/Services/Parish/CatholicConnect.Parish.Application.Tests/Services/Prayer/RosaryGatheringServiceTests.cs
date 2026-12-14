namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="RosaryGatheringService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the mapping of the outcomes of its methods.
    /// </summary>
    public class RosaryGatheringServiceTests
    {
        private readonly FakeGatheringRepository _repository = new();
        private readonly RecordingLogger<RosaryGatheringService> _logger = new();

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private RosaryGatheringService Service(UserContextData? user = null)
        {
            return new RosaryGatheringService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Without a user the list answers UnAuthorized, and a repository failure answers InternalServerError and logs.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_WithoutAUser_Or_WhenTheRepositoryThrows_Fails()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetRosaryGatheringsAsync();
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Empty(_repository.Calls);

            _repository.Throws = true;
            var failed = await Service().GetRosaryGatheringsAsync();
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The list returns the gatherings with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsTheGatherings()
        {
            var result = await Service().GetRosaryGatheringsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<List<RosaryGatheringResult>>(result.ResultData));
        }
    }
}
