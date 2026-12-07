namespace CatholicConnect.Event.Application.Tests.Services.ParticipantDirectory
{
    /// <summary>
    /// Tests for <see cref="ParticipantDirectoryService"/>: the page answer, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ParticipantDirectoryServiceTests
    {
        private readonly FakeParticipantDirectoryRepository _repository = new();

        private ParticipantDirectoryService Service(UserContextData? user = null)
        {
            return new ParticipantDirectoryService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ParticipantDirectoryService>.Instance);
        }

        [Fact]
        public async Task GetParticipantListAsync_Always_ReturnsThePage()
        {
            var query = new ParticipantDirectoryQueryDTO { Search = "an" };

            var result = await Service().GetParticipantListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Participants, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetParticipantListAsync_NoUser_ReturnsUnAuthorizedAndReadsNothing()
        {
            var result = await Service(TestUsers.Anonymous()).GetParticipantListAsync(new ParticipantDirectoryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetParticipantListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParticipantListAsync(new ParticipantDirectoryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void ParticipantDirectoryResult_HasNoPasswordColumn()
        {
            Assert.DoesNotContain(typeof(ParticipantDirectoryResult).GetProperties(), property => property.Name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        }
    }
}
