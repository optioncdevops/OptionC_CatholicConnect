namespace CatholicConnect.Parish.Application.Tests.Services.FamilyProfile
{
    /// <summary>
    /// Tests for <see cref="FamilyProfileService"/>: the profile, an account without a member, every outcome of the Head of Family's update, the
    /// unauthenticated refusal and the exception path, each with its exact status code and message.
    /// </summary>
    public class FamilyProfileServiceTests
    {
        private readonly FakeFamilyProfileRepository _repository = new();
        private readonly RecordingLogger<FamilyProfileService> _logger = new();

        /// <summary>Gets every outcome of the update procedure with the status code and message the service gives it.</summary>
        public static TheoryData<FamilyProfileSaveStatus, int, string> UpdateOutcomes { get; } = new()
        {
            { FamilyProfileSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { FamilyProfileSaveStatus.NoMember, ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember },
            { FamilyProfileSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.FamilyProfileUpdateNotAllowed },
            { FamilyProfileSaveStatus.NotHead, ErrorCodes.Forbidden, ParishMessages.FamilyProfileNotHead },
            { FamilyProfileSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry },
            { FamilyProfileSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired },
            { FamilyProfileSaveStatus.EmailNotAllowed, ErrorCodes.Conflict, ParishMessages.FamilyProfileEmailNotAllowed }
        };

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

        /// <summary>Each outcome of the update procedure gives its status and message, and the form is passed on unchanged.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(UpdateOutcomes))]
        public async Task UpdateOwnFamilyAsync_Outcome_ReturnsTheStatusAndMessage(FamilyProfileSaveStatus status, int code, string message)
        {
            _repository.UpdateOutcome = new FamilyProfileSaveResult { Result = (int)status };
            var input = new FamilyProfileUpdateDTO { HomePhone = "5551234567", Email = "smiths@example.org" };

            var result = await Service().UpdateOwnFamilyAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedUpdate);
        }

        /// <summary>An outcome the service does not know answers SaveFailed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnFamilyAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.UpdateOutcome = new FamilyProfileSaveResult { Result = -99 };

            var result = await Service().UpdateOwnFamilyAsync(new FamilyProfileUpdateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>A request without a user is refused before anything is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateOwnFamilyAsync(new FamilyProfileUpdateDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing save answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOwnFamilyAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().UpdateOwnFamilyAsync(new FamilyProfileUpdateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.UpdateFamilyProfileFailed);
        }
    }
}
