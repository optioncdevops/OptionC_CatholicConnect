namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="AdorationAdorerService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the mapping of the outcomes of its methods.
    /// </summary>
    public class AdorationAdorerServiceTests
    {
        private readonly FakeGatheringRepository _repository = new();
        private readonly RecordingLogger<AdorationAdorerService> _logger = new();

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private AdorationAdorerService Service(UserContextData? user = null)
        {
            return new AdorationAdorerService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Without a user the list answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAdorationAdorersAsync(new AdorationAdorerQueryDTO { Id = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The list answers InternalServerError and logs when the repository throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetAdorationAdorersAsync(new AdorationAdorerQueryDTO { Id = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The list returns the repository page with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsThePage()
        {
            var result = await Service().GetAdorationAdorersAsync(new AdorationAdorerQueryDTO { Id = 1 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<ContentPersonResult>>(result.ResultData).TotalCount);
        }
    }
}
