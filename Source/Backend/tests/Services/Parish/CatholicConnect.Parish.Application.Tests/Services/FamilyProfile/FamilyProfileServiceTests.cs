namespace CatholicConnect.Parish.Application.Tests.Services.FamilyProfile
{
    /// <summary>
    /// Tests for <see cref="FamilyProfileService"/>: the profile, an account without a member, the unauthenticated refusal and the exception path, each with its
    /// exact status code and message.
    /// </summary>
    public class FamilyProfileServiceTests
    {
        private readonly FakeFamilyProfileRepository _repository = new();
        private readonly RecordingLogger<FamilyProfileService> _logger = new();

        private FamilyProfileService Service(UserContextData? user = null)
        {
            return new FamilyProfileService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        [Fact]
        public async Task GetOwnFamilyAsync_Profile_ReturnsSuccessWithTheProfile()
        {
            _repository.Profile = new FamilyProfileResult { Family = new FamilyProfileFamilyResult { Id = 6, Name = "Smith" }, Members = [new FamilyProfileMemberResult { Id = 4, IsSelf = true }] };

            var result = await Service().GetOwnFamilyAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        [Fact]
        public async Task GetOwnFamilyAsync_NoMember_ReturnsNotFoundWithTheMessage()
        {
            _repository.Profile = null;

            var result = await Service().GetOwnFamilyAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.MemberPortalNotAMember, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetOwnFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetOwnFamilyAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOwnFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOwnFamilyAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetFamilyProfileFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
