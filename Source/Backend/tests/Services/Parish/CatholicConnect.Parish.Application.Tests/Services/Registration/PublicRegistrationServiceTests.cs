namespace CatholicConnect.Parish.Application.Tests.Services.Registration
{
    /// <summary>
    /// Tests for <see cref="PublicRegistrationService"/>: the page of a key (found with the parish's study levels, programs and occupations, unknown, empty key
    /// without a database call), the family and member submissions
    /// (Created without the id, every refusal of MapSubmitRefusal with its status and message), the exception paths and the null inputs.
    /// </summary>
    public class PublicRegistrationServiceTests
    {
        private readonly FakeRegistrationRepository _repository = new();

        private PublicRegistrationService Service()
        {
            return new PublicRegistrationService(_repository, NullLogger<PublicRegistrationService>.Instance);
        }

        [Fact]
        public async Task GetFormAsync_KnownKey_ReturnsSuccessWithThePage()
        {
            var key = Guid.NewGuid();

            var result = await Service().GetFormAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Form, result.ResultData);
            Assert.Equal(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFormAsync_KnownKey_ReturnsTheMemberFormListsOfTheParish()
        {
            _repository.Form = new RegistrationFormResult
            {
                StudyLevels = [new LookupResult { Id = 3, Name = "Graduate" }],
                Programs = [new ProgramOptionResult { Id = 7, Name = "Engineering", StudyLevelId = 3 }],
                Occupations = [new LookupResult { Id = 5, Name = "Teacher" }]
            };

            var result = await Service().GetFormAsync(Guid.NewGuid());

            var form = Assert.IsType<RegistrationFormResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(3, Assert.Single(form.StudyLevels).Id);
            Assert.Equal(3, Assert.Single(form.Programs).StudyLevelId);
            Assert.Equal("Teacher", Assert.Single(form.Occupations).Name);
        }

        [Fact]
        public async Task GetFormAsync_UnknownKey_ReturnsNotFoundWithTheLinkMessage()
        {
            _repository.Form = null;

            var result = await Service().GetFormAsync(Guid.NewGuid());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationLinkInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetFormAsync_EmptyKey_ReturnsNotFoundWithoutReading()
        {
            var result = await Service().GetFormAsync(Guid.Empty);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetFormAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFormAsync(Guid.NewGuid());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SubmitFamilyAsync_Saved_ReturnsCreatedWithoutTheId()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = 41 };
            var input = new PublicFamilyRegistrationDTO { Key = Guid.NewGuid() };

            var result = await Service().SubmitFamilyAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.RegistrationSubmitted, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SubmitMemberAsync_Saved_ReturnsCreatedWithoutTheId()
        {
            _repository.Outcome = new RegistrationSaveResult { Result = 42 };
            var input = new PublicMemberRegistrationDTO { Key = Guid.NewGuid() };

            var result = await Service().SubmitMemberAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Equal([nameof(IRegistrationRepository.SubmitMemberAsync)], _repository.Calls);
        }

        [Theory]
        [InlineData(RegistrationSaveStatus.Closed, ErrorCodes.Conflict, ParishMessages.RegistrationClosed)]
        [InlineData(RegistrationSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.RegistrationEmailExists)]
        [InlineData(RegistrationSaveStatus.NotFound, ErrorCodes.NotFound, ParishMessages.RegistrationLinkInvalid)]
        public async Task SubmitFamilyAsync_Refused_ReturnsTheStatusAndMessage(RegistrationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new RegistrationSaveResult { Result = (int)status };

            var result = await Service().SubmitFamilyAsync(new PublicFamilyRegistrationDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SubmitMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SubmitMemberAsync(new PublicMemberRegistrationDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SubmitFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SubmitFamilyAsync(new PublicFamilyRegistrationDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task Submissions_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SubmitFamilyAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SubmitMemberAsync(null!));
        }

        [Theory]
        [InlineData(RegistrationSaveStatus.NotFound, ErrorCodes.NotFound, ParishMessages.RegistrationLinkInvalid)]
        [InlineData(RegistrationSaveStatus.Closed, ErrorCodes.Conflict, ParishMessages.RegistrationClosed)]
        [InlineData(RegistrationSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.RegistrationEmailExists)]
        [InlineData(RegistrationSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(RegistrationSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(RegistrationSaveStatus.MemberCountInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.NoMember)]
        [InlineData(RegistrationSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ParishSelectionInvalid)]
        [InlineData(RegistrationSaveStatus.AlreadyDecided, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(RegistrationSaveStatus.AddressMissing, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(RegistrationSaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((RegistrationSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapSubmitRefusal_EveryOutcome_MapsToItsStatusAndMessage(RegistrationSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = PublicRegistrationService.MapSubmitRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
