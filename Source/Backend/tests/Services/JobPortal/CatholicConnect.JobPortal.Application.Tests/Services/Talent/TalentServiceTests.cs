namespace CatholicConnect.JobPortal.Application.Tests.Services.Talent
{
    /// <summary>
    /// Hand-written fake of ITalentRepository: answers what a test sets and records the last input.
    /// </summary>
    public sealed class FakeTalentRepository: ITalentRepository
    {
        /// <summary>Gets or sets the Result code of every read.</summary>
        public int ReadResult { get; set; } = (int)TalentStatus.Done;

        /// <summary>Gets or sets the filters.</summary>
        public TalentFiltersResult Filters { get; set; } = new() { AnyPlace = true };

        /// <summary>Gets or sets the search page.</summary>
        public PagedResult<TalentRowResult> Page { get; set; } = new() { Items = [new TalentRowResult { Id = 3, FirstName = "Dora", LastName = "Seeker" }], TotalCount = 1 };

        /// <summary>Gets or sets the profile.</summary>
        public TalentProfileResult? Profile { get; set; } = new() { Id = 3, Reach = 1, ProfileJson = "{\"FirstName\":\"Dora\",\"LastName\":\"Seeker\",\"Headline\":\"Organist\",\"Skills\":[{\"Name\":\"Organ\"}]}" };

        /// <summary>Gets or sets the invite form.</summary>
        public InviteJobsResult InviteJobs { get; set; } = new() { SeekerName = "Dora Seeker" };

        /// <summary>Gets or sets the Sent Invitations page.</summary>
        public PagedResult<SentInvitationResult> Sent { get; set; } = new();

        /// <summary>Gets or sets the answer of every write.</summary>
        public TalentResult Write { get; set; } = new() { Result = (int)TalentStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers the configured filters.</summary>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<TalentFiltersResult>> GetTalentFiltersAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<TalentFiltersResult> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Filters : null });
        }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<PagedResult<TalentRowResult>>> SearchTalentAsync(TalentQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<PagedResult<TalentRowResult>> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Page : null });
        }

        /// <summary>Answers the configured profile.</summary>
        /// <param name="id">The person's account id.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<TalentProfileResult>> GetTalentProfileAsync(int id)
        {
            LastInput = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<TalentProfileResult> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Profile : null });
        }

        /// <summary>Answers the configured form.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<InviteJobsResult>> GetInviteJobsAsync(TalentInviteJobQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<InviteJobsResult> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? InviteJobs : null });
        }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The read.</returns>
        public Task<TalentReadResult<PagedResult<SentInvitationResult>>> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new TalentReadResult<PagedResult<SentInvitationResult>> { Result = ReadResult, Data = ReadResult == (int)TalentStatus.Done ? Sent : null });
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<TalentResult> InviteToApplyAsync(InvitationDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="id">The invitation id.</param>
        /// <returns>The write.</returns>
        public Task<TalentResult> WithdrawInvitationAsync(int id)
        {
            LastInput = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Tests for <see cref="TalentService"/> (PHASE.md D7-5 to D7-9): every TalentStatus code of each action becomes its status and catalog message (one 404
    /// "Profile not found." for every person out of reach, 429 for the rate, the person's received limit and the profile cap, 422 for a page past 1,000 rows), the profile JSON is read without an e-mail, and every exception
    /// path is logged as an error with ids only (never a name, a search text or a note).
    /// </summary>
    public class TalentServiceTests
    {
        private readonly FakeTalentRepository _repository = new();

        private readonly RecordingLogger<TalentService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private TalentService Service()
        {
            return new TalentService(_repository, new UserContextData { UserId = 7 }, _logger);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetTalentFiltersAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;

            var result = await Service().GetTalentFiltersAsync();

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(code == TalentStatus.Done ? _repository.Filters : null, result.ResultData);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.TalentFiltersInvalid)]
        [InlineData(TalentStatus.PageTooFar, ErrorCodes.UnprocessableEntity, JobPortalMessages.TalentSearchTooDeep)]
        [InlineData(TalentStatus.TooManyProfiles, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        [InlineData(TalentStatus.TooManyUnitProfiles, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        [InlineData((TalentStatus)0, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task SearchTalentAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;
            var query = new TalentQueryDTO { Search = "organ", SkillIds = [1, 2] };

            var result = await Service().SearchTalentAsync(query);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(query, _repository.LastInput);
            Assert.Equal(code == TalentStatus.Done ? _repository.Page : null, result.ResultData);
        }

        [Fact]
        public async Task GetTalentProfileAsync_InReach_ReadsTheProfileWithoutAnEmail()
        {
            var result = await Service().GetTalentProfileAsync(3);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            var profile = Assert.IsType<TalentProfileResult>(result.ResultData);
            Assert.Equal(("Dora", "Organist", "Organ"), (profile.Profile.FirstName, profile.Profile.Headline, Assert.Single(profile.Profile.Skills).Name));
            Assert.Null(typeof(SnapshotProfileResult).GetProperty("Email"));
            Assert.DoesNotContain("email", JsonSerializer.Serialize(profile, JsonSerializerOptions.Web), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(3, _repository.LastInput);
        }

        [Fact]
        public async Task GetTalentProfileAsync_UnreadableJson_AnswersAnEmptyProfileAndLogsAWarning()
        {
            _repository.Profile = new TalentProfileResult { Id = 3, ProfileJson = "not json" };

            var result = await Service().GetTalentProfileAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.IsType<TalentProfileResult>(result.ResultData).Profile.FirstName);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        [Theory]
        [InlineData(TalentStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.TooManyProfiles, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.TalentProfilesTooMany)]
        [InlineData(TalentStatus.TooManyUnitProfiles, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.TalentUnitProfilesTooMany)]
        [InlineData(TalentStatus.Invalid, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetTalentProfileAsync_MapsEveryRefusal(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;

            var result = await Service().GetTalentProfileAsync(3);

            Assert.Equal((status, message, null), (result.StatusCode, result.StatusMessage, result.ResultData));
        }

        [Fact]
        public async Task GetTalentProfileAsync_DoneWithoutAPerson_Returns404()
        {
            _repository.Profile = null;

            var result = await Service().GetTalentProfileAsync(3);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.JobNotFound, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetInviteJobsAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;
            var query = new TalentInviteJobQueryDTO { SeekerId = 3 };

            var result = await Service().GetInviteJobsAsync(query);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(query, _repository.LastInput);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetSentInvitationsAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.ReadResult = (int)code;

            var result = await Service().GetSentInvitationsAsync(new TalentSentInvitationQueryDTO { Status = 1 });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(42, ErrorCodes.Created, JobPortalMessages.InvitationSent)]
        [InlineData((int)TalentStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.TalentProfileNotFound)]
        [InlineData((int)TalentStatus.JobNotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData((int)TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData((int)TalentStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.InvitationMessageInvalid)]
        [InlineData((int)TalentStatus.CannotSeeJob, ErrorCodes.Conflict, JobPortalMessages.InvitationCannotSeeJob)]
        [InlineData((int)TalentStatus.GroupLimitedJob, ErrorCodes.Conflict, JobPortalMessages.InvitationGroupLimitedJob)]
        [InlineData((int)TalentStatus.AlreadyApplied, ErrorCodes.Conflict, JobPortalMessages.InvitationAlreadyApplied)]
        [InlineData((int)TalentStatus.AlreadyInvited, ErrorCodes.Conflict, JobPortalMessages.InvitationAlreadyInvited)]
        [InlineData((int)TalentStatus.TooManyInvitations, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.InvitationsTooFast)]
        [InlineData((int)TalentStatus.PersonUnitLimit, ErrorCodes.UnprocessableEntity, JobPortalMessages.InvitationPersonUnitLimit)]
        [InlineData((int)TalentStatus.PersonLimit, JobPortalErrorCodes.TooManyRequests, JobPortalMessages.InvitationsTooFast)]
        [InlineData((int)TalentStatus.PageTooFar, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((int)TalentStatus.NotChangeable, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((int)TalentStatus.TooManyProfiles, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((int)TalentStatus.TooManyUnitProfiles, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task InviteToApplyAsync_MapsEveryResult(int code, int status, string message)
        {
            _repository.Write = new TalentResult { Result = code };
            var input = new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Please apply." };

            var result = await Service().InviteToApplyAsync(input);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.LastInput);
            Assert.Equal(code > 0 ? code : null, (result.ResultData as TalentSavedResult)?.Id);
        }

        [Theory]
        [InlineData(TalentStatus.Done, ErrorCodes.Success, JobPortalMessages.InvitationWithdrawn)]
        [InlineData(TalentStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.InvitationNotFound)]
        [InlineData(TalentStatus.NotAllowed, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(TalentStatus.NotChangeable, ErrorCodes.Conflict, JobPortalMessages.InvitationNotChangeable)]
        [InlineData(TalentStatus.AlreadyInvited, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task WithdrawInvitationAsync_MapsEveryResult(TalentStatus code, int status, string message)
        {
            _repository.Write = new TalentResult { Result = (int)code };

            var result = await Service().WithdrawInvitationAsync(9);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(9, _repository.LastInput);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_Returns500AndLogsTheErrorWithIdsOnly()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetTalentFiltersAsync(),
                await service.SearchTalentAsync(new TalentQueryDTO { Search = "Secret Keyword" }),
                await service.GetTalentProfileAsync(3),
                await service.GetInviteJobsAsync(new TalentInviteJobQueryDTO { SeekerId = 3, Search = "Secret Title" }),
                await service.GetSentInvitationsAsync(new TalentSentInvitationQueryDTO { Search = "Secret Name" }),
                await service.InviteToApplyAsync(new InvitationDTO { SeekerId = 3, JobId = 5, Message = "Secret Note" }),
                await service.WithdrawInvitationAsync(9)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
            Assert.All(_logger.Entries, entry => Assert.DoesNotContain("Secret", entry.Message, StringComparison.Ordinal));
        }
    }
}
