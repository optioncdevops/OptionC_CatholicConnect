namespace CatholicConnect.Seminary.Application.Tests.Services.Milestone
{
    /// <summary>
    /// Hand-written fake of IMilestoneRepository: answers the configured outcome and petition, or throws, and records the calls.
    /// </summary>
    public sealed class FakeMilestoneRepository: IMilestoneRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the petition GetByIdAsync answers.</summary>
        public PetitionDetailResult Petition { get; set; } = new() { Result = 1, Petition = new PetitionResult() };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call and answers the value, or throws.</summary>
        /// <typeparam name="T">The type of the answer.</typeparam>
        /// <param name="method">The method.</param>
        /// <param name="value">The answer.</param>
        /// <returns>The answer.</returns>
        public Task<T> Answer<T>(string method, T value)
        {
            Calls.Add(method);
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(value);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<MilestoneLookupsResult> GetLookupsAsync()
        {
            return Answer(nameof(GetLookupsAsync), new MilestoneLookupsResult());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<PetitionListResult>> GetListAsync(PetitionQueryDTO query)
        {
            return Answer(nameof(GetListAsync), new PagedResult<PetitionListResult>());
        }

        /// <summary>Answers Petition.</summary>
        /// <param name="id">The petition (ignored).</param>
        /// <returns>The configured petition.</returns>
        public Task<PetitionDetailResult> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), Petition);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The petition (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(AddPetitionDTO input)
        {
            return Answer(nameof(AddAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The facts (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveFactsAsync(PetitionFactsDTO input)
        {
            return Answer(nameof(SaveFactsAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The petition (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> OpenVotingAsync(PetitionRefDTO input)
        {
            return Answer(nameof(OpenVotingAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The vote (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> VoteAsync(PetitionVoteDTO input)
        {
            return Answer(nameof(VoteAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The recommendation (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SendToSponsorAsync(SendToSponsorDTO input)
        {
            return Answer(nameof(SendToSponsorAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The decision (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RecordDecisionAsync(PetitionDecisionDTO input)
        {
            return Answer(nameof(RecordDecisionAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The ceremony (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RecordCeremonyAsync(CeremonyDTO input)
        {
            return Answer(nameof(RecordCeremonyAsync), Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="MilestoneService"/>: every method refuses a caller without an entered seminary before any data is touched and answers 500 when the repository fails; a found
    /// petition answers 200 with every check labelled and anything else 404; every outcome of every change becomes its status code and message; Add answers 201 with the new id.
    /// </summary>
    public class MilestoneServiceTests
    {
        private readonly FakeMilestoneRepository _repository = new();

        /// <summary>Gets every method of the service.</summary>
        public static TheoryData<string> AllMethods => new()
        {
            nameof(MilestoneService.GetLookupsAsync), nameof(MilestoneService.GetListAsync), nameof(MilestoneService.GetByIdAsync), nameof(MilestoneService.AddAsync),
            nameof(MilestoneService.SaveFactsAsync), nameof(MilestoneService.OpenVotingAsync), nameof(MilestoneService.VoteAsync), nameof(MilestoneService.SendToSponsorAsync),
            nameof(MilestoneService.RecordDecisionAsync), nameof(MilestoneService.RecordCeremonyAsync),
        };

        /// <summary>Gets every outcome each change's procedure returns, with the status code and message it must become.</summary>
        public static TheoryData<string, int, int, string> Outcomes => new()
        {
            { nameof(MilestoneService.AddAsync), 12, ErrorCodes.Created, ErrorMessages.SavedSuccessfully },
            { nameof(MilestoneService.AddAsync), -1, ErrorCodes.Conflict, SeminaryMessages.PetitionExists },
            { nameof(MilestoneService.AddAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.AddAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.SaveFactsAsync), 1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(MilestoneService.SaveFactsAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.SaveFactsAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.SaveFactsAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.OpenVotingAsync), 1, ErrorCodes.Success, SeminaryMessages.VotingOpened },
            { nameof(MilestoneService.OpenVotingAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.OpenVotingAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.OpenVotingAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.VoteAsync), 1, ErrorCodes.Success, SeminaryMessages.VoteRecorded },
            { nameof(MilestoneService.VoteAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.VoteAsync), -23, ErrorCodes.Forbidden, SeminaryMessages.VoteExcluded },
            { nameof(MilestoneService.VoteAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.VoteAsync), -30, ErrorCodes.Forbidden, SeminaryMessages.NotAVoter },
            { nameof(MilestoneService.SendToSponsorAsync), 1, ErrorCodes.Success, SeminaryMessages.PetitionSent },
            { nameof(MilestoneService.SendToSponsorAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.SendToSponsorAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.SendToSponsorAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.SendToSponsorAsync), -42, ErrorCodes.UnprocessableEntity, SeminaryMessages.ChecksFailed },
            { nameof(MilestoneService.RecordDecisionAsync), 1, ErrorCodes.Success, SeminaryMessages.DecisionRecorded },
            { nameof(MilestoneService.RecordDecisionAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.RecordDecisionAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.RecordDecisionAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.RecordCeremonyAsync), 1, ErrorCodes.Success, SeminaryMessages.CeremonyRecorded },
            { nameof(MilestoneService.RecordCeremonyAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(MilestoneService.RecordCeremonyAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(MilestoneService.RecordCeremonyAsync), -24, ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState },
            { nameof(MilestoneService.RecordCeremonyAsync), -43, ErrorCodes.UnprocessableEntity, SeminaryMessages.DimissorialRequired },
            { nameof(MilestoneService.RecordCeremonyAsync), -44, ErrorCodes.UnprocessableEntity, SeminaryMessages.BishopRequired },
            { nameof(MilestoneService.RecordCeremonyAsync), -99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
        };

        /// <summary>Gets every check type with its label and canon.</summary>
        public static TheoryData<byte, string, string> Checks => new()
        {
            { 1, SeminaryMessages.CheckAdmittedLabel, MilestoneStatusMap.CanonCandidacy },
            { 2, SeminaryMessages.CheckCandidacyLabel, MilestoneStatusMap.CanonCandidacy },
            { 3, SeminaryMessages.CheckLectorLabel, MilestoneStatusMap.CanonMinistries },
            { 4, SeminaryMessages.CheckMinistriesLabel, MilestoneStatusMap.CanonMinistries },
            { 5, SeminaryMessages.CheckAcolyteIntervalLabel, MilestoneStatusMap.CanonMinistries },
            { 6, SeminaryMessages.CheckAge23Label, MilestoneStatusMap.CanonAge },
            { 7, SeminaryMessages.CheckVowsLabel, MilestoneStatusMap.CanonCelibacy },
            { 8, SeminaryMessages.CheckCelibacyLabel, MilestoneStatusMap.CanonCelibacy },
            { 9, SeminaryMessages.CheckAge25Label, MilestoneStatusMap.CanonAge },
            { 10, SeminaryMessages.CheckDiaconateIntervalLabel, MilestoneStatusMap.CanonAge },
            { 11, SeminaryMessages.CheckLetterLabel, "" },
            { 12, SeminaryMessages.CheckFreedomLabel, MilestoneStatusMap.CanonFreedom },
            { 13, SeminaryMessages.CheckRetreatLabel, MilestoneStatusMap.CanonRetreat },
            { 14, SeminaryMessages.CheckScrutinyLabel, MilestoneStatusMap.CanonScrutiny },
            { 15, SeminaryMessages.CheckCertificatesLabel, MilestoneStatusMap.CanonCertificates },
        };

        private MilestoneService Service(UserContextData? user = null)
        {
            return new MilestoneService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<MilestoneService>.Instance);
        }

        private static Task<ResultArgs> Run(MilestoneService service, string method)
        {
            return method switch
            {
                nameof(MilestoneService.GetLookupsAsync) => service.GetLookupsAsync(),
                nameof(MilestoneService.GetListAsync) => service.GetListAsync(new PetitionQueryDTO()),
                nameof(MilestoneService.GetByIdAsync) => service.GetByIdAsync(3),
                nameof(MilestoneService.AddAsync) => service.AddAsync(new AddPetitionDTO { SeminarianId = 4, Milestone = 2 }),
                nameof(MilestoneService.SaveFactsAsync) => service.SaveFactsAsync(new PetitionFactsDTO { Id = 3 }),
                nameof(MilestoneService.OpenVotingAsync) => service.OpenVotingAsync(new PetitionRefDTO { Id = 3 }),
                nameof(MilestoneService.VoteAsync) => service.VoteAsync(new PetitionVoteDTO { Id = 3, Vote = 1 }),
                nameof(MilestoneService.SendToSponsorAsync) => service.SendToSponsorAsync(new SendToSponsorDTO { Id = 3, Recommendation = 1 }),
                nameof(MilestoneService.RecordDecisionAsync) => service.RecordDecisionAsync(new PetitionDecisionDTO { Id = 3, Decision = 4, AuthorityName = "Bishop" }),
                _ => service.RecordCeremonyAsync(new CeremonyDTO { Id = 3 }),
            };
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_NoSeminaryEntered_Answers401AndTouchesNothing(string method)
        {
            var result = await Run(Service(new UserContextData { UserId = 41 }), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_RepositoryThrows_Answers500(string method)
        {
            _repository.Throw = true;

            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [MemberData(nameof(Outcomes))]
        public async Task Change_Outcome_AnswersItsStatusAndMessage(string method, int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([method], _repository.Calls);
        }

        [Fact]
        public async Task AddAsync_Created_ReturnsTheNewId()
        {
            _repository.Outcome = 12;

            var result = await Service().AddAsync(new AddPetitionDTO());

            Assert.Equal(12, result.ResultData);
        }

        [Fact]
        public async Task AddAsync_Refused_ReturnsNoData()
        {
            _repository.Outcome = SetupLimits.ResultDuplicate;

            var result = await Service().AddAsync(new AddPetitionDTO());

            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(nameof(MilestoneService.GetLookupsAsync))]
        [InlineData(nameof(MilestoneService.GetListAsync))]
        [InlineData(nameof(MilestoneService.GetByIdAsync))]
        public async Task Read_Answers200WithItsMessage(string method)
        {
            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
        }

        [Theory]
        [MemberData(nameof(Checks))]
        public async Task GetByIdAsync_LabelsEveryCheck(byte checkType, string label, string canon)
        {
            _repository.Petition = new PetitionDetailResult { Result = 1, Petition = new PetitionResult(), Checks = [new MilestoneCheckResult { CheckType = checkType }] };

            var result = await Service().GetByIdAsync(3);

            var check = Assert.Single(Assert.IsType<PetitionDetailResult>(result.ResultData).Checks);
            Assert.Equal(label, check.Label);
            Assert.Equal(canon, check.Canon);
        }

        [Theory]
        [InlineData(-6)]
        [InlineData(1)]
        public async Task GetByIdAsync_NotFoundOrNoRow_Answers404(int outcome)
        {
            _repository.Petition = new PetitionDetailResult { Result = outcome };

            var result = await Service().GetByIdAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }
    }
}
