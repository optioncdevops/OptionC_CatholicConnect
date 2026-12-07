namespace CatholicConnect.Seminary.Application.Tests.Services.Formation
{
    /// <summary>
    /// Hand-written fake of IFormationRepository: answers the configured outcome, grid and checks, or throws, and records the calls.
    /// </summary>
    public sealed class FakeFormationRepository: IFormationRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the grid GetGridAsync answers.</summary>
        public PagedResult<FormationRowResult> Grid { get; set; } = new();

        /// <summary>Gets or sets the checks GetChecksAsync answers.</summary>
        public ProposalChecksResult Checks { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers Grid, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>The configured grid.</returns>
        public Task<PagedResult<FormationRowResult>> GetGridAsync(FormationQueryDTO query)
        {
            Calls.Add(nameof(GetGridAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Grid);
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ProposalResult>> GetProposalsAsync(ProposalQueryDTO query)
        {
            Calls.Add(nameof(GetProposalsAsync));
            return Task.FromResult(new PagedResult<ProposalResult>());
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<FormationLookupsResult> GetLookupsAsync()
        {
            Calls.Add(nameof(GetLookupsAsync));
            return Task.FromResult(new FormationLookupsResult());
        }

        /// <summary>Answers Checks.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>The configured checks.</returns>
        public Task<ProposalChecksResult> GetChecksAsync(ProposalChecksQueryDTO query)
        {
            Calls.Add(nameof(GetChecksAsync));
            return Task.FromResult(Checks);
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The proposal (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ProposeAsync(ProposeStageDTO input)
        {
            return Change(nameof(ProposeAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The proposal (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ApproveAsync(ProposalDecisionDTO input)
        {
            return Change(nameof(ApproveAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The rejection (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RejectAsync(RejectProposalDTO input)
        {
            return Change(nameof(RejectAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The assignment (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AssignFormatorAsync(AssignFormatorDTO input)
        {
            return Change(nameof(AssignFormatorAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The director (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input)
        {
            return Change(nameof(SaveSpiritualDirectorAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The changes (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveYearLevelsAsync(YearLevelChangesDTO input)
        {
            return Change(nameof(SaveYearLevelsAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The move (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SkipStageAsync(SkipStageDTO input)
        {
            return Change(nameof(SkipStageAsync));
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The decision (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> DecideLeaveAsync(LeaveDecisionDTO input)
        {
            return Change(nameof(DecideLeaveAsync));
        }

        /// <summary>Records a change and answers Outcome, or throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>The outcome.</returns>
        public Task<int> Change(string method)
        {
            Calls.Add(method);
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="FormationService"/>: every method refuses a caller without an entered seminary before any data is touched and answers 500 when the repository fails; every grid row
    /// gets its tooltip and every check its label; a seminarian the caller does not see answers 404 on the checks; every outcome of every change becomes its status code and message.
    /// </summary>
    public class FormationServiceTests
    {
        private readonly FakeFormationRepository _repository = new();

        /// <summary>Gets every method of the service.</summary>
        public static TheoryData<string> AllMethods => new()
        {
            nameof(FormationService.GetGridAsync), nameof(FormationService.GetProposalsAsync), nameof(FormationService.GetLookupsAsync), nameof(FormationService.GetChecksAsync),
            nameof(FormationService.ProposeAsync), nameof(FormationService.ApproveAsync), nameof(FormationService.RejectAsync), nameof(FormationService.AssignFormatorAsync),
            nameof(FormationService.SaveSpiritualDirectorAsync), nameof(FormationService.SaveYearLevelsAsync), nameof(FormationService.SkipStageAsync), nameof(FormationService.DecideLeaveAsync),
        };

        /// <summary>Gets the methods whose repository call the fake can make throw.</summary>
        public static TheoryData<string> ThrowingMethods => new()
        {
            nameof(FormationService.GetGridAsync), nameof(FormationService.ProposeAsync), nameof(FormationService.ApproveAsync), nameof(FormationService.RejectAsync),
            nameof(FormationService.AssignFormatorAsync), nameof(FormationService.SaveSpiritualDirectorAsync), nameof(FormationService.SaveYearLevelsAsync), nameof(FormationService.SkipStageAsync),
            nameof(FormationService.DecideLeaveAsync),
        };

        /// <summary>Gets every outcome each change's procedure returns, with the status code and message it must become.</summary>
        public static TheoryData<string, int, int, string> Outcomes => new()
        {
            { nameof(FormationService.ProposeAsync), 1, ErrorCodes.Created, SeminaryMessages.ProposalSent },
            { nameof(FormationService.ProposeAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.ProposeAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.ProposeAsync), -16, ErrorCodes.Forbidden, SeminaryMessages.ProposeNotYours },
            { nameof(FormationService.ProposeAsync), -17, ErrorCodes.UnprocessableEntity, SeminaryMessages.MoveNotPossible },
            { nameof(FormationService.ProposeAsync), -18, ErrorCodes.UnprocessableEntity, SeminaryMessages.CheckNotMet },
            { nameof(FormationService.ProposeAsync), -19, ErrorCodes.UnprocessableEntity, SeminaryMessages.YearLevelNotOfStage },
            { nameof(FormationService.ApproveAsync), 1, ErrorCodes.Success, SeminaryMessages.ProposalApproved },
            { nameof(FormationService.ApproveAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.ApproveAsync), -12, ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusChangeNotPossible },
            { nameof(FormationService.ApproveAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.ApproveAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(FormationService.RejectAsync), 1, ErrorCodes.Success, SeminaryMessages.ProposalRejected },
            { nameof(FormationService.RejectAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.RejectAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(FormationService.AssignFormatorAsync), 1, ErrorCodes.Success, SeminaryMessages.FormatorAssigned },
            { nameof(FormationService.AssignFormatorAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.AssignFormatorAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.AssignFormatorAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(FormationService.AssignFormatorAsync), -20, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormatorRequired },
            { nameof(FormationService.AssignFormatorAsync), -22, ErrorCodes.UnprocessableEntity, SeminaryMessages.DirectorConflict },
            { nameof(FormationService.SaveSpiritualDirectorAsync), 1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(FormationService.SaveSpiritualDirectorAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.SaveSpiritualDirectorAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.SaveSpiritualDirectorAsync), -21, ErrorCodes.Forbidden, SeminaryMessages.AdminRequired },
            { nameof(FormationService.SaveSpiritualDirectorAsync), -22, ErrorCodes.UnprocessableEntity, SeminaryMessages.DirectorConflict },
            { nameof(FormationService.SaveYearLevelsAsync), 1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(FormationService.SaveYearLevelsAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.SaveYearLevelsAsync), -19, ErrorCodes.UnprocessableEntity, SeminaryMessages.YearLevelNotOfStage },
            { nameof(FormationService.SaveYearLevelsAsync), -21, ErrorCodes.Forbidden, SeminaryMessages.AdminRequired },
            { nameof(FormationService.SkipStageAsync), 1, ErrorCodes.Success, SeminaryMessages.StageChanged },
            { nameof(FormationService.SkipStageAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.SkipStageAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.SkipStageAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
            { nameof(FormationService.SkipStageAsync), -17, ErrorCodes.UnprocessableEntity, SeminaryMessages.MoveNotPossible },
            { nameof(FormationService.SkipStageAsync), -19, ErrorCodes.UnprocessableEntity, SeminaryMessages.YearLevelNotOfStage },
            { nameof(FormationService.SkipStageAsync), -99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { nameof(FormationService.DecideLeaveAsync), 1, ErrorCodes.Success, SeminaryMessages.LeaveDecisionSaved },
            { nameof(FormationService.DecideLeaveAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(FormationService.DecideLeaveAsync), -13, ErrorCodes.UnprocessableEntity, SeminaryMessages.FormationDateInvalid },
            { nameof(FormationService.DecideLeaveAsync), -15, ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired },
        };

        private FormationService Service(UserContextData? user = null)
        {
            return new FormationService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<FormationService>.Instance);
        }

        private static Task<ResultArgs> Run(FormationService service, string method)
        {
            return method switch
            {
                nameof(FormationService.GetGridAsync) => service.GetGridAsync(new FormationQueryDTO()),
                nameof(FormationService.GetProposalsAsync) => service.GetProposalsAsync(new ProposalQueryDTO()),
                nameof(FormationService.GetLookupsAsync) => service.GetLookupsAsync(),
                nameof(FormationService.GetChecksAsync) => service.GetChecksAsync(new ProposalChecksQueryDTO { SeminarianId = 4, StageId = 3 }),
                nameof(FormationService.ProposeAsync) => service.ProposeAsync(new ProposeStageDTO { SeminarianId = 4, StageId = 2 }),
                nameof(FormationService.ApproveAsync) => service.ApproveAsync(new ProposalDecisionDTO { Id = 9 }),
                nameof(FormationService.RejectAsync) => service.RejectAsync(new RejectProposalDTO { Id = 9, Reason = "Not yet." }),
                nameof(FormationService.AssignFormatorAsync) => service.AssignFormatorAsync(new AssignFormatorDTO { SeminarianIds = [4], StaffId = 3 }),
                nameof(FormationService.SaveSpiritualDirectorAsync) => service.SaveSpiritualDirectorAsync(new SpiritualDirectorDTO { SeminarianId = 4, DirectorName = "Fr. Paul" }),
                nameof(FormationService.SaveYearLevelsAsync) => service.SaveYearLevelsAsync(new YearLevelChangesDTO()),
                nameof(FormationService.SkipStageAsync) => service.SkipStageAsync(new SkipStageDTO { Reason = "Prior study.", SponsorApprovedBy = "Bishop" }),
                _ => service.DecideLeaveAsync(new LeaveDecisionDTO { SponsorApprovedBy = "Bishop" }),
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
        [MemberData(nameof(ThrowingMethods))]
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
        public async Task GetGridAsync_FillsTheTooltipOfEveryClosedProposal()
        {
            _repository.Grid = new PagedResult<FormationRowResult> { Items = [new FormationRowResult { ProposeBlock = FormationLimits.BlockPending }, new FormationRowResult { ProposeBlock = FormationLimits.BlockNone }] };

            var result = await Service().GetGridAsync(new FormationQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<PagedResult<FormationRowResult>>(result.ResultData).Items;
            Assert.Equal(SeminaryMessages.ProposePending, rows[0].ProposeReason);
            Assert.Null(rows[1].ProposeReason);
        }

        [Theory]
        [InlineData(nameof(FormationService.GetProposalsAsync))]
        [InlineData(nameof(FormationService.GetLookupsAsync))]
        public async Task Read_Answers200WithItsMessage(string method)
        {
            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
        }

        [Fact]
        public async Task GetChecksAsync_NotYours_Answers404()
        {
            _repository.Checks = new ProposalChecksResult { Result = AdmissionLimits.ResultNotFound };

            var result = await Service().GetChecksAsync(new ProposalChecksQueryDTO { SeminarianId = 4, StageId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetChecksAsync_LabelsEveryCheck()
        {
            _repository.Checks = new ProposalChecksResult { Result = 1, Checks = [new ProposalCheckResult { CheckType = 1 }, new ProposalCheckResult { CheckType = 2 }, new ProposalCheckResult { CheckType = 3 }, new ProposalCheckResult { CheckType = 4 }] };

            var result = await Service().GetChecksAsync(new ProposalChecksQueryDTO { SeminarianId = 4, StageId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var checks = Assert.IsType<List<ProposalCheckResult>>(result.ResultData);
            Assert.Equal([SeminaryMessages.CheckEvaluationLabel, SeminaryMessages.CheckPhilosophyLabel, SeminaryMessages.CheckTheologyLabel, SeminaryMessages.CheckDiaconateLabel], checks.Select(check => check.Label));
        }
    }
}
