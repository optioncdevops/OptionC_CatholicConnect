namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Formation
{
    /// <summary>
    /// Data access of Formation (module 5; Seminary.usp_Formation_Manage, script 631): the grid, the pending proposals, the lists, the checks of a move and the formation decisions. The
    /// seminary and the caller always come from UserContextData; who sees whom and who may decide are checked in SQL Server.
    /// </summary>
    public interface IFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminarians in formation the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation grid.
        /// Request Flow: FormationService.GetGridAsync() -> IFormationRepository.GetGridAsync() -> SQL Server.
        /// Validation Details: FormationQueryDTOValidator ran before the action.
        /// Business Logic: Admin every Active or On Leave seminarian, Formator his assigned seminarians; filtered, paged, searched and sorted in SQL Server; each row carries its ProposeBlock.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.One.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<FormationRowResult>> GetGridAsync(FormationQueryDTO query);

        /// <summary>
        /// Reads one page of the pending proposals of the seminarians the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Proposals card.
        /// Request Flow: FormationService.GetProposalsAsync() -> IFormationRepository.GetProposalsAsync() -> SQL Server.
        /// Validation Details: ProposalQueryDTOValidator ran before the action.
        /// Business Logic: The proposals (StageRecord Status 1) of the seminarians the caller sees; paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Two.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<ProposalResult>> GetProposalsAsync(ProposalQueryDTO query);

        /// <summary>
        /// Reads the lists of the Formation page and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the forms of the Formation page.
        /// Request Flow: FormationService.GetLookupsAsync() -> IFormationRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller's flags (Admin, Formation Decisions), the stages, and the active year levels, Formators and staff of the entered seminary.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Three.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<FormationLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads the checks of a move of a seminarian to a stage.
        /// </summary>
        /// <remarks>
        /// Purpose: The checks shown in Propose Next Stage.
        /// Request Flow: FormationService.GetChecksAsync() -> IFormationRepository.GetChecksAsync() -> SQL Server.
        /// Validation Details: ProposalChecksQueryDTOValidator ran before the action.
        /// Business Logic: The released evaluation, the credit minimums before Configuration and the Diaconate before Vocational Synthesis; -6 when the caller does not see him.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Four.
        /// Response Details: The outcome and the checks.
        /// </remarks>
        /// <param name="query">The seminarian and the stage.</param>
        /// <returns>The outcome and the checks.</returns>
        Task<ProposalChecksResult> GetChecksAsync(ProposalChecksQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a proposal of the next stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Next Stage.
        /// Request Flow: FormationService.ProposeAsync() -> IFormationRepository.ProposeAsync() -> SQL Server.
        /// Validation Details: ProposeStageDTOValidator ran before the action.
        /// Business Logic: His Formator or an Admin; Active, the next PPF stage, no pending proposal, every check met; the deciding Admins are notified.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Five.
        /// Response Details: 1, or -6, -13, -16, -17, -18, -19.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ProposeAsync(ProposeStageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending proposal: the seminarian moves to the proposed stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve (Formation Decisions group).
        /// Request Flow: FormationService.ApproveAsync() -> IFormationRepository.ApproveAsync() -> SQL Server.
        /// Validation Details: ProposalDecisionDTOValidator ran before the action.
        /// Business Logic: Closes the current stage on the effective date and opens the proposed one; the proposer and the seminarian are notified.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Six.
        /// Response Details: 1, or -6, -12, -13, -15.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ApproveAsync(ProposalDecisionDTO input);

        /// <summary>
        /// Rejects a pending proposal with a reason.
        /// </summary>
        /// <remarks>
        /// Purpose: Reject (Formation Decisions group).
        /// Request Flow: FormationService.RejectAsync() -> IFormationRepository.RejectAsync() -> SQL Server.
        /// Validation Details: RejectProposalDTOValidator ran before the action.
        /// Business Logic: The proposal becomes Rejected with the reason; the proposer is notified.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Seven.
        /// Response Details: 1, or -6, -15.
        /// </remarks>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RejectAsync(RejectProposalDTO input);

        /// <summary>
        /// Assigns a Formator to seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Assign Formator (Formation Decisions group).
        /// Request Flow: FormationService.AssignFormatorAsync() -> IFormationRepository.AssignFormatorAsync() -> SQL Server.
        /// Validation Details: AssignFormatorDTOValidator ran before the action.
        /// Business Logic: Closes each previous assignment on the first day and opens the new one; refuses his spiritual director; the Formator is notified.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or -6, -13, -15, -20, -22.
        /// </remarks>
        /// <param name="input">The seminarians, the Formator and the first day.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> AssignFormatorAsync(AssignFormatorDTO input);

        /// <summary>
        /// Records a spiritual director (name and dates only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record Spiritual Director (Admin).
        /// Request Flow: FormationService.SaveSpiritualDirectorAsync() -> IFormationRepository.SaveSpiritualDirectorAsync() -> SQL Server.
        /// Validation Details: SpiritualDirectorDTOValidator ran before the action.
        /// Business Logic: Closes the open record and adds the new one; refuses his Formator.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Nine.
        /// Response Details: 1, or -6, -13, -21, -22.
        /// </remarks>
        /// <param name="input">The seminarian, the director and the dates.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input);

        /// <summary>
        /// Saves year level changes, all or nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Year Levels (Admin).
        /// Request Flow: FormationService.SaveYearLevelsAsync() -> IFormationRepository.SaveYearLevelsAsync() -> SQL Server.
        /// Validation Details: YearLevelChangesDTOValidator ran before the action.
        /// Business Logic: Each year level must be of his current stage; the seminarian, his current stage record and the current academic year are updated.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or -6, -19, -21.
        /// </remarks>
        /// <param name="input">The changes.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SaveYearLevelsAsync(YearLevelChangesDTO input);

        /// <summary>
        /// Records an out-of-order stage change with the sponsor's approval.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Stage Out Of Order (Formation Decisions group).
        /// Request Flow: FormationService.SkipStageAsync() -> IFormationRepository.SkipStageAsync() -> SQL Server.
        /// Validation Details: SkipStageDTOValidator ran before the action.
        /// Business Logic: Rejects a pending proposal, closes the current stage and opens the new one as a skip with the reason and the sponsor's approval.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1, or -6, -13, -15, -17, -19.
        /// </remarks>
        /// <param name="input">The move, the reason and the sponsor's approval.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SkipStageAsync(SkipStageDTO input);

        /// <summary>
        /// Records the sponsor's decision on the leave that waits for it.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Sponsor Decision on a leave (Formation Decisions group).
        /// Request Flow: FormationService.DecideLeaveAsync() -> IFormationRepository.DecideLeaveAsync() -> SQL Server.
        /// Validation Details: LeaveDecisionDTOValidator ran before the action.
        /// Business Logic: The open leave waiting for the sponsor becomes Approved or Not Approved with who decided and when.
        /// Repository Interaction: StoredProcedure.FormationManage, ActionId DefaultNumber.Twelve.
        /// Response Details: 1, or -6, -13, -15.
        /// </remarks>
        /// <param name="input">The seminarian and the decision.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> DecideLeaveAsync(LeaveDecisionDTO input);

        #endregion PUT Methods
    }
}
