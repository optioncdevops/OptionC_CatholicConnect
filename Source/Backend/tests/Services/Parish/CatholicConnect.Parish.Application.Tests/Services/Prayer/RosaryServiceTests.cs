namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="RosaryService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, otherwise the Rosary with the standard message.
    /// </summary>
    public class RosaryServiceTests
    {
        private readonly FakeRosaryRepository _repository = new();
        private readonly RecordingLogger<RosaryService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRosary_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new RosaryService(_repository, TestUsers.Anonymous(), _logger).GetRosaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRosary_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new RosaryService(_repository, TestUsers.SignedIn(), _logger).GetRosaryAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A signed-in caller gets the Rosary with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRosary_ReturnsTheRosary()
        {
            var result = await new RosaryService(_repository, TestUsers.SignedIn(), _logger).GetRosaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<RosaryResult>(result.ResultData).Prayers);
        }
    }
}
