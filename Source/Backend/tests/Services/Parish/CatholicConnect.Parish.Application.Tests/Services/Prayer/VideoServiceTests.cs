namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="VideoService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the outcomes mapped to 200 and 404.
    /// </summary>
    public class VideoServiceTests
    {
        private readonly FakeLivestreamRepository _repository = new();
        private readonly RecordingLogger<VideoService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new VideoService(_repository, TestUsers.Anonymous(), _logger).SaveProgressAsync(new VideoProgressDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new VideoService(_repository, TestUsers.SignedIn(), _logger).SaveProgressAsync(new VideoProgressDTO { Id = 1, Status = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The outcomes map to 200 with the saved message and 404 with the not-found message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ParishMessages.VideoNotFound)]
        public async Task Save_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await new VideoService(_repository, TestUsers.SignedIn(), _logger).SaveProgressAsync(new VideoProgressDTO { Id = 1, Status = 2 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
