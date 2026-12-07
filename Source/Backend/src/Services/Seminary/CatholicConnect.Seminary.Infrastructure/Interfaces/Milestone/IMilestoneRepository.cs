namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Milestone
{
    /// <summary>
    /// Data access of Milestones (module 9; Seminary.usp_Milestone_Manage, script 635): the lists, petitions, their canonical checks and their steps. The seminary and the caller always come
    /// from UserContextData; who sees which petition, the vote and the Formation Decisions group are checked in SQL Server.
    /// </summary>
    public interface IMilestoneRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Milestones pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and Add Petition.
        /// Request Flow: MilestoneService.GetLookupsAsync() -> IMilestoneRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The Active seminarians only for an Admin with Formation Decisions.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.One.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<MilestoneLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads one page of the petitions the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Milestones list.
        /// Request Flow: MilestoneService.GetListAsync() -> IMilestoneRepository.GetListAsync() -> SQL Server.
        /// Validation Details: PetitionQueryDTOValidator ran before the action.
        /// Business Logic: Admin every petition, Formator his seminarians' and every one in Voting, Faculty those in Voting; paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Two.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<PetitionListResult>> GetListAsync(PetitionQueryDTO query);

        /// <summary>
        /// Reads one petition with its canonical checks, votes and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The petition page.
        /// Request Flow: MilestoneService.GetByIdAsync() -> IMilestoneRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result -6 when not found or not visible; the checks are computed now and their result kept on the petition.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Three.
        /// Response Details: The outcome and, when found, the petition and its parts.
        /// </remarks>
        /// <param name="id">The petition.</param>
        /// <returns>The outcome and the petition.</returns>
        Task<PetitionDetailResult> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Enters a paper petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Petition (Formation Decisions group).
        /// Request Flow: MilestoneService.AddAsync() -> IMilestoneRepository.AddAsync() -> SQL Server.
        /// Validation Details: AddPetitionDTOValidator ran before the action.
        /// Business Logic: One open or received petition per seminarian and milestone.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Four.
        /// Response Details: The new id, or -1, -6, -15.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>The new id, or a negative result code.</returns>
        Task<int> AddAsync(AddPetitionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the facts the canonical checks need.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Petition Details (Formation Decisions group).
        /// Request Flow: MilestoneService.SaveFactsAsync() -> IMilestoneRepository.SaveFactsAsync() -> SQL Server.
        /// Validation Details: PetitionFactsDTOValidator ran before the action.
        /// Business Logic: Only while Petitioned or Voting; the last check result is cleared.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Five.
        /// Response Details: 1, or -6, -15, -24.
        /// </remarks>
        /// <param name="input">The petition and its facts.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SaveFactsAsync(PetitionFactsDTO input);

        /// <summary>
        /// Opens the vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Voting (Formation Decisions group).
        /// Request Flow: MilestoneService.OpenVotingAsync() -> IMilestoneRepository.OpenVotingAsync() -> SQL Server.
        /// Validation Details: PetitionRefDTOValidator ran before the action.
        /// Business Logic: Petitioned becomes Voting; the voters are notified.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Six.
        /// Response Details: 1, or -6, -15, -24.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> OpenVotingAsync(PetitionRefDTO input);

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: MilestoneService.VoteAsync() -> IMilestoneRepository.VoteAsync() -> SQL Server.
        /// Validation Details: PetitionVoteDTOValidator ran before the action.
        /// Business Logic: Only while Voting; his spiritual director is refused (audited).
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Seven.
        /// Response Details: 1, or -6, -23, -24, -30.
        /// </remarks>
        /// <param name="input">The petition, the vote and the comment.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> VoteAsync(PetitionVoteDTO input);

        /// <summary>
        /// Records the recommendation and sends the petition to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Send To Sponsor (Formation Decisions group).
        /// Request Flow: MilestoneService.SendToSponsorAsync() -> IMilestoneRepository.SendToSponsorAsync() -> SQL Server.
        /// Validation Details: SendToSponsorDTOValidator ran before the action.
        /// Business Logic: Only while Petitioned or Voting, and only when every canonical check passes.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or -6, -15, -24, -42.
        /// </remarks>
        /// <param name="input">The petition, the recommendation and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SendToSponsorAsync(SendToSponsorDTO input);

        /// <summary>
        /// Records the sponsor's decision.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Decision (Formation Decisions group).
        /// Request Flow: MilestoneService.RecordDecisionAsync() -> IMilestoneRepository.RecordDecisionAsync() -> SQL Server.
        /// Validation Details: PetitionDecisionDTOValidator ran before the action.
        /// Business Logic: Only once sent; the seminarian is notified.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Nine.
        /// Response Details: 1, or -6, -15, -24.
        /// </remarks>
        /// <param name="input">The petition and the decision.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RecordDecisionAsync(PetitionDecisionDTO input);

        /// <summary>
        /// Records the ceremony: the milestone is received.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Ceremony (Formation Decisions group).
        /// Request Flow: MilestoneService.RecordCeremonyAsync() -> IMilestoneRepository.RecordCeremonyAsync() -> SQL Server.
        /// Validation Details: CeremonyDTOValidator ran before the action.
        /// Business Logic: Only once Called; an ordination needs the ordaining bishop and, for a religious or another bishop, the dimissorial letter; Priesthood ordains and closes the stage.
        /// Repository Interaction: StoredProcedure.MilestoneManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or -6, -15, -24, -43, -44.
        /// </remarks>
        /// <param name="input">The petition and the ceremony.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RecordCeremonyAsync(CeremonyDTO input);

        #endregion PUT Methods
    }
}
