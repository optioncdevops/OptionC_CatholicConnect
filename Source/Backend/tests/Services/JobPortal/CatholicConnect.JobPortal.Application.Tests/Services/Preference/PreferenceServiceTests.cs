namespace CatholicConnect.JobPortal.Application.Tests.Services.Preference
{
    /// <summary>
    /// Hand-written fake of IPreferenceRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakePreferenceRepository: IPreferenceRepository
    {
        /// <summary>Gets or sets the preferences answered by the read (null = not a Job Seeker).</summary>
        public PreferencesResult? Preferences { get; set; }

        /// <summary>Gets or sets the answer of the save.</summary>
        public SeekerResult Answer { get; set; } = new() { Result = (int)SeekerStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the preferences the save received.</summary>
        public PreferencesDTO? Saved { get; private set; }

        /// <summary>Gets the query the picker received.</summary>
        public PreferencePlaceQueryDTO? Query { get; private set; }

        /// <summary>Answers the configured preferences.</summary>
        /// <returns>The preferences, or null.</returns>
        public Task<PreferencesResult?> GetPreferencesAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Preferences);
        }

        /// <summary>Records the query and answers one place.</summary>
        /// <param name="query">The query.</param>
        /// <returns>One page with one place.</returns>
        public Task<PagedResult<PreferencePlaceResult>> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query)
        {
            Query = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<PreferencePlaceResult> { Items = [new PreferencePlaceResult { Kind = 3, Id = 9, Name = "St. Example" }], TotalCount = 1 });
        }

        /// <summary>Records the save and answers the configured result.</summary>
        /// <param name="input">The preferences.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SavePreferencesAsync(PreferencesDTO input)
        {
            Saved = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="PreferenceService"/>: the preferences of the token's account (Forbidden when it is not a Job Seeker), the place picker, and every
    /// SeekerStatus of the save mapped to its status and catalog message (Open to Work for a minor is 422, D3-8).
    /// </summary>
    public class PreferenceServiceTests
    {
        private readonly FakePreferenceRepository _repository = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private PreferenceService Service()
        {
            return new PreferenceService(_repository, new UserContextData { UserId = 7 }, NullLogger<PreferenceService>.Instance);
        }

        [Fact]
        public async Task GetPreferencesAsync_Seeker_ReturnsThePreferences()
        {
            _repository.Preferences = new PreferencesResult { EmploymentTypeIds = [1], IsAdult = true };

            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Preferences, result.ResultData);
        }

        [Fact]
        public async Task GetPreferencesAsync_NotASeeker_ReturnsForbidden()
        {
            var result = await Service().GetPreferencesAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.SeekerOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetPreferencePlacesAsync_ReturnsThePageAndPassesTheQuery()
        {
            var query = new PreferencePlaceQueryDTO { PlaceKind = 3, Search = "St" };

            var result = await Service().GetPreferencePlacesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, Assert.IsType<PagedResult<PreferencePlaceResult>>(result.ResultData).TotalCount);
            Assert.Same(query, _repository.Query);
        }

        [Theory]
        [InlineData(SeekerStatus.Done, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(SeekerStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerStatus.OpenToWorkAdultsOnly, ErrorCodes.UnprocessableEntity, JobPortalMessages.OpenToWorkAdultsOnly)]
        [InlineData(SeekerStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid)]
        [InlineData(SeekerStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.PreferenceChoiceInvalid)]
        [InlineData(SeekerStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SavePreferencesAsync_EachOutcome_MapsToItsStatusAndMessage(SeekerStatus status, int expected, string message)
        {
            _repository.Answer = new SeekerResult { Result = (int)status };
            var input = new PreferencesDTO { OpenToWork = true };

            var result = await Service().SavePreferencesAsync(input);

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.Saved);
        }

        [Fact]
        public async Task Calls_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPreferencesAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPreferencePlacesAsync(new PreferencePlaceQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().SavePreferencesAsync(new PreferencesDTO())).StatusCode);
        }
    }
}
