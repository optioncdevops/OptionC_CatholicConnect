namespace CatholicConnect.Institution.Application.Tests.Services.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileService"/> (IN20): success, not found, a request without an account or with the choice token, and the exception path, with the exact status
    /// code and message.
    /// </summary>
    public class ProfileServiceTests
    {
        private readonly FakeProfileRepository _repository = new();

        private ProfileService Service(UserContextData user)
        {
            return new ProfileService(_repository, user, NullLogger<ProfileService>.Instance);
        }

        [Fact]
        public async Task GetProfile_Found_AnswersTheProfile()
        {
            var result = await Service(TestData.Token(14, 1)).GetProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Profile, result.ResultData);
        }

        [Fact]
        public async Task GetProfile_NoRow_AnswersNotFound()
        {
            _repository.Profile = null;

            var result = await Service(TestData.Token(14, 1)).GetProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, 14)]
        [InlineData(52, 0)]
        public async Task EveryMethod_NoAccountOrChoiceToken_AnswersUnAuthorizedWithoutReadingData(int userId, int institutionId)
        {
            var user = new UserContextData { UserId = userId, InstitutionId = institutionId, PortalRole = 1 };

            var read = await Service(user).GetProfileAsync();
            var save = await Service(user).UpdateProfileAsync(new ProfileDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, read.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, save.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, save.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UpdateProfile_AnswersTheOutcome(int rows, int status, string message)
        {
            _repository.Rows = rows;

            var result = await Service(TestData.Token(14, 1)).UpdateProfileAsync(new ProfileDTO { FirstName = "Ada", LastName = "Lee" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var read = await Service(TestData.Token(14, 1)).GetProfileAsync();
            var save = await Service(TestData.Token(14, 1)).UpdateProfileAsync(new ProfileDTO());

            Assert.Equal(ErrorCodes.InternalServerError, read.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, save.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, save.StatusMessage);
        }

        [Fact]
        public async Task UpdateProfile_Null_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service(TestData.Token(14, 1)).UpdateProfileAsync(null!));
        }
    }
}
