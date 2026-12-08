namespace CatholicConnect.JobPortal.Application.Tests.Services.Profile
{
    /// <summary>
    /// Hand-written fake of IProfileRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeProfileRepository: IProfileRepository
    {
        /// <summary>Gets or sets the profile answered by the read.</summary>
        public ProfileResult Profile { get; set; } = new();

        /// <summary>Gets or sets the answer of every save.</summary>
        public SeekerResult Answer { get; set; } = new() { Result = (int)SeekerStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the summary the save received.</summary>
        public ProfileSummaryDTO? Summary { get; private set; }

        /// <summary>Gets the section saves received, in order: the ActionId and the JSON.</summary>
        public List<(DefaultNumber ActionId, string Json)> Sections { get; } = [];

        /// <summary>Answers the configured profile.</summary>
        /// <returns>The profile.</returns>
        public Task<ProfileResult> GetMyProfileAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Answers empty options.</summary>
        /// <returns>The options.</returns>
        public Task<ProfileOptionsResult> GetProfileOptionsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new ProfileOptionsResult());
        }

        /// <summary>Records the summary and answers the configured result.</summary>
        /// <param name="input">The summary.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveProfileSummaryAsync(ProfileSummaryDTO input)
        {
            Summary = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the experiences save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveExperiencesAsync(ExperiencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Four, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the education entries save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveEducationAsync(EducationListDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Five, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the certifications save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveCertificationsAsync(CertificationsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Six, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the skills save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The skill ids.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveSkillsAsync(ProfileSkillsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Seven, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the languages save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveLanguagesAsync(LanguagesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Eight, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the badge choices save with the ActionId the real repository passes, and answers the configured result.</summary>
        /// <param name="input">The choices.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveBadgesAsync(BadgesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Sections.Add((DefaultNumber.Nine, input.ToSqlJson()));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="ProfileService"/>: the profile of the token's account with the completeness computed on read (D3-6), each section saved with its own
    /// ActionId (4 to 9) and every SeekerStatus mapped to its status and catalog message.
    /// </summary>
    public class ProfileServiceTests
    {
        private readonly FakeProfileRepository _repository = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private ProfileService Service()
        {
            return new ProfileService(_repository, new UserContextData { UserId = 7 }, NullLogger<ProfileService>.Instance);
        }

        [Fact]
        public async Task GetMyProfileAsync_Seeker_ComputesTheCompleteness()
        {
            _repository.Profile = new ProfileResult
            {
                Account = new ProfileAccountResult { Email = "seeker@example.invalid", IsAdult = true },
                CompletenessItems = [new() { Code = "headline", IsDone = true }, new() { Code = "about", IsDone = true }, new() { Code = "experience" }, new() { Code = "education", IsDone = true }, new() { Code = "skills" }, new() { Code = "languages", IsDone = true }, new() { Code = "resume" }, new() { Code = "preferences", IsDone = true }]
            };

            var result = await Service().GetMyProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var profile = Assert.IsType<ProfileResult>(result.ResultData);
            Assert.Equal(62, profile.Completeness.Percent);
            Assert.Equal(["experience", "skills", "resume"], profile.Completeness.Missing);
        }

        [Fact]
        public async Task GetMyProfileAsync_NotASeeker_ReturnsForbiddenWithoutData()
        {
            var result = await Service().GetMyProfileAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.SeekerOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetProfileOptionsAsync_ReturnsTheOptions()
        {
            var result = await Service().GetProfileOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<ProfileOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMyProfileAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetProfileOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task SaveProfileSummaryAsync_Done_ReturnsSavedAndPassesTheBody()
        {
            var input = new ProfileSummaryDTO { Headline = "Teacher" };

            var result = await Service().SaveProfileSummaryAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.Summary);
        }

        [Fact]
        public async Task SaveSections_CallTheirOwnRepositoryMethods()
        {
            var service = Service();

            await service.SaveExperiencesAsync(new ExperiencesDTO());
            await service.SaveEducationAsync(new EducationListDTO());
            await service.SaveCertificationsAsync(new CertificationsDTO());
            await service.SaveSkillsAsync(new ProfileSkillsDTO { SkillIds = [3, 4] });
            await service.SaveLanguagesAsync(new LanguagesDTO());
            await service.SaveBadgesAsync(new BadgesDTO());

            Assert.Equal([DefaultNumber.Four, DefaultNumber.Five, DefaultNumber.Six, DefaultNumber.Seven, DefaultNumber.Eight, DefaultNumber.Nine], _repository.Sections.Select(section => section.ActionId));
            Assert.Equal("[3,4]", _repository.Sections[3].Json);
        }

        [Theory]
        [InlineData(SeekerStatus.Done, ErrorCodes.Success)]
        [InlineData(SeekerStatus.NotSeeker, ErrorCodes.Forbidden)]
        [InlineData(SeekerStatus.Invalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(SeekerStatus.LookupInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(SeekerStatus.NotFound, ErrorCodes.InternalServerError)]
        public async Task SaveSkillsAsync_EachOutcome_MapsToItsStatus(SeekerStatus status, int expected)
        {
            _repository.Answer = new SeekerResult { Result = (int)status };

            var result = await Service().SaveSkillsAsync(new ProfileSkillsDTO());

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task SaveSkillsAsync_LookupInvalid_SaysTheChoiceIsNoLongerAvailable()
        {
            _repository.Answer = new SeekerResult { Result = (int)SeekerStatus.LookupInvalid };

            var result = await Service().SaveSkillsAsync(new ProfileSkillsDTO());

            Assert.Equal(JobPortalMessages.ProfileLookupInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task Saves_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveProfileSummaryAsync(new ProfileSummaryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SaveBadgesAsync(new BadgesDTO())).StatusCode);
        }
    }
}
