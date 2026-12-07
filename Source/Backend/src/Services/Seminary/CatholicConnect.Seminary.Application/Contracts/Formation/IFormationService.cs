namespace CatholicConnect.Seminary.Application.Contracts.Formation
{
    /// <summary>
    /// Service contract of Formation (module 5; URD 5, 7.5, 8.5, 8.8): the grid, the pending proposals, the lists, the checks of a move, and the formation decisions (propose, approve,
    /// reject, assign Formator, spiritual director, year levels, out-of-order stage change, the sponsor's decision on a leave). Every method answers ResultArgs with the API's message.
    /// </summary>
    public interface IFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminarians in formation the caller sees, with the tooltip of every closed Propose Next Stage.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation grid.
        /// Request Flow: FormationController.GetFormation() -> IFormationService.GetGridAsync() -> IFormationRepository.GetGridAsync().
        /// Validation Details: FormationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Every row gets the text of its ProposeBlock from the catalog.
        /// Service Interaction: Calls IFormationRepository.GetGridAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetGridAsync(FormationQueryDTO query);

        /// <summary>
        /// Returns one page of the pending proposals of the seminarians the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Proposals card.
        /// Request Flow: FormationController.GetFormationProposals() -> IFormationService.GetProposalsAsync() -> IFormationRepository.GetProposalsAsync().
        /// Validation Details: ProposalQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IFormationRepository.GetProposalsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetProposalsAsync(ProposalQueryDTO query);

        /// <summary>
        /// Returns the lists of the Formation page and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the forms of the Formation page.
        /// Request Flow: FormationController.GetFormationLookups() -> IFormationService.GetLookupsAsync() -> IFormationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IFormationRepository.GetLookupsAsync().
        /// Response Details: Success with a FormationLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns the checks of a move of a seminarian to a stage, with their labels.
        /// </summary>
        /// <remarks>
        /// Purpose: The checks shown in Propose Next Stage.
        /// Request Flow: FormationController.GetProposalChecks() -> IFormationService.GetChecksAsync() -> IFormationRepository.GetChecksAsync().
        /// Validation Details: ProposalChecksQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A seminarian the caller does not see answers NotFound; every check gets its label from the catalog.
        /// Service Interaction: Calls IFormationRepository.GetChecksAsync().
        /// Response Details: Success with the checks; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The seminarian and the stage.</param>
        /// <returns>ResultArgs containing the checks.</returns>
        Task<ResultArgs> GetChecksAsync(ProposalChecksQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a proposal of the next stage.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Next Stage.
        /// Request Flow: FormationController.ProposeStage() -> IFormationService.ProposeAsync() -> IFormationRepository.ProposeAsync().
        /// Validation Details: ProposeStageDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the proposal; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.ProposeAsync().
        /// Response Details: Created "Proposal Sent For Approval."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ProposeAsync(ProposeStageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve (Formation Decisions group).
        /// Request Flow: FormationController.ApproveProposal() -> IFormationService.ApproveAsync() -> IFormationRepository.ApproveAsync().
        /// Validation Details: ProposalDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 moves the seminarian; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.ApproveAsync().
        /// Response Details: Success "Approved. The Sponsor Can Now See The New Stage."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveAsync(ProposalDecisionDTO input);

        /// <summary>
        /// Rejects a pending proposal with a reason.
        /// </summary>
        /// <remarks>
        /// Purpose: Reject (Formation Decisions group).
        /// Request Flow: FormationController.RejectProposal() -> IFormationService.RejectAsync() -> IFormationRepository.RejectAsync().
        /// Validation Details: RejectProposalDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the rejection; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.RejectAsync().
        /// Response Details: Success "Proposal Rejected."; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectAsync(RejectProposalDTO input);

        /// <summary>
        /// Assigns a Formator to seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Assign Formator (Formation Decisions group).
        /// Request Flow: FormationController.AssignFormator() -> IFormationService.AssignFormatorAsync() -> IFormationRepository.AssignFormatorAsync().
        /// Validation Details: AssignFormatorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the assignment; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.AssignFormatorAsync().
        /// Response Details: Success "Formator Assigned."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminarians, the Formator and the first day.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AssignFormatorAsync(AssignFormatorDTO input);

        /// <summary>
        /// Records a spiritual director (name and dates only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record Spiritual Director (Admin).
        /// Request Flow: FormationController.SaveSpiritualDirector() -> IFormationService.SaveSpiritualDirectorAsync() -> IFormationRepository.SaveSpiritualDirectorAsync().
        /// Validation Details: SpiritualDirectorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the record; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.SaveSpiritualDirectorAsync().
        /// Response Details: Success "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminarian, the director and the dates.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSpiritualDirectorAsync(SpiritualDirectorDTO input);

        /// <summary>
        /// Saves year level changes, all or nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Year Levels (Admin).
        /// Request Flow: FormationController.SaveYearLevels() -> IFormationService.SaveYearLevelsAsync() -> IFormationRepository.SaveYearLevelsAsync().
        /// Validation Details: YearLevelChangesDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.SaveYearLevelsAsync().
        /// Response Details: Success "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The changes.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveYearLevelsAsync(YearLevelChangesDTO input);

        /// <summary>
        /// Records an out-of-order stage change with the sponsor's approval.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Stage Out Of Order (Formation Decisions group).
        /// Request Flow: FormationController.SkipStage() -> IFormationService.SkipStageAsync() -> IFormationRepository.SkipStageAsync().
        /// Validation Details: SkipStageDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the change; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.SkipStageAsync().
        /// Response Details: Success "Saved. The Sponsor Can Now See The New Stage."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The move, the reason and the sponsor's approval.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SkipStageAsync(SkipStageDTO input);

        /// <summary>
        /// Records the sponsor's decision on the leave that waits for it.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Sponsor Decision on a leave (Formation Decisions group).
        /// Request Flow: FormationController.DecideLeave() -> IFormationService.DecideLeaveAsync() -> IFormationRepository.DecideLeaveAsync().
        /// Validation Details: LeaveDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the decision; the negative outcomes map through FormationStatusMap.
        /// Service Interaction: Calls IFormationRepository.DecideLeaveAsync().
        /// Response Details: Success "Sponsor Decision Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminarian and the decision.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DecideLeaveAsync(LeaveDecisionDTO input);

        #endregion PUT Methods
    }
}
