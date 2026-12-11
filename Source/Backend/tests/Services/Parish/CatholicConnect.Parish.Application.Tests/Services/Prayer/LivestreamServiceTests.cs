namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="LivestreamService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, otherwise the tab with the standard message.
    /// </summary>
    public class LivestreamServiceTests
    {
        private readonly FakeLivestreamRepository _repository = new();
        private readonly RecordingLogger<LivestreamService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetLivestream_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new LivestreamService(_repository, TestUsers.Anonymous(), _logger).GetLivestreamAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetLivestream_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new LivestreamService(_repository, TestUsers.SignedIn(), _logger).GetLivestreamAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A signed-in caller gets the tab with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetLivestream_ReturnsTheTab()
        {
            var result = await new LivestreamService(_repository, TestUsers.SignedIn(), _logger).GetLivestreamAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Single(Assert.IsType<LivestreamResult>(result.ResultData).Homilies);
        }
    }
}
