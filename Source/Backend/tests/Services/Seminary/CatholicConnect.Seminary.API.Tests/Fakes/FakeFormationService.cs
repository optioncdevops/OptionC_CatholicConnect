namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IFormationService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeFormationService: IFormationService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetGridAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGridAsync(FormationQueryDTO query)
        {
            return Record(nameof(GetGridAsync), query);
        }

        /// <summary>Records GetProposalsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProposalsAsync(ProposalQueryDTO query)
        {
            return Record(nameof(GetProposalsAsync), query);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records GetChecksAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetChecksAsync(ProposalChecksQueryDTO query)
        {
            return Record(nameof(GetChecksAsync), query);
        }

        /// <summary>Records ProposeAsync.</summary>
        /// <param name="input">The proposal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ProposeAsync(ProposeStageDTO input)
        {
            return Record(nameof(ProposeAsync), input);
        }

        /// <summary>Records ApproveAsync.</summary>
        /// <param name="input">The proposal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAsync(ProposalDecisionDTO input)
        {
            return Record(nameof(ApproveAsync), input);
        }

        /// <summary>Records RejectAsync.</summary>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectAsync(RejectProposalDTO input)
        {
            return Record(nameof(RejectAsync), input);
        }

        /// <summary>Records AssignFormatorAsync.</summary>
        /// <param name="input">The assignment.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AssignFormatorAsync(AssignFormatorDTO input)
        {
            return Record(nameof(AssignFormatorAsync), input);
        }

        /// <summary>Records SaveSpiritualDirectorAsync.</summary>
        /// <param name="input">The director.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input)
        {
            return Record(nameof(SaveSpiritualDirectorAsync), input);
        }

        /// <summary>Records SaveYearLevelsAsync.</summary>
        /// <param name="input">The changes.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveYearLevelsAsync(YearLevelChangesDTO input)
        {
            return Record(nameof(SaveYearLevelsAsync), input);
        }

        /// <summary>Records SkipStageAsync.</summary>
        /// <param name="input">The move.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SkipStageAsync(SkipStageDTO input)
        {
            return Record(nameof(SkipStageAsync), input);
        }

        /// <summary>Records DecideLeaveAsync.</summary>
        /// <param name="input">The decision.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DecideLeaveAsync(LeaveDecisionDTO input)
        {
            return Record(nameof(DecideLeaveAsync), input);
        }
    }
}
