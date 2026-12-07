namespace CatholicConnect.Seminary.Application.Contracts.Milestone
{
    /// <summary>
    /// Service contract of Milestones (module 9; URD 7.9, 8.7): the lists, petitions with their canonical checks, the vote, sending to the sponsor, the decision and the ceremony. Every method
    /// answers ResultArgs with the API's message.
    /// </summary>
    public interface IMilestoneService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Milestones pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and Add Petition.
        /// Request Flow: MilestoneController.GetMilestoneLookups() -> IMilestoneService.GetLookupsAsync() -> IMilestoneRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IMilestoneRepository.GetLookupsAsync().
        /// Response Details: Success with a MilestoneLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns one page of the petitions the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The Milestones list.
        /// Request Flow: MilestoneController.GetPetitions() -> IMilestoneService.GetListAsync() -> IMilestoneRepository.GetListAsync().
        /// Validation Details: PetitionQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IMilestoneRepository.GetListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(PetitionQueryDTO query);

        /// <summary>
        /// Returns one petition with its canonical checks (labelled), votes and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The petition page.
        /// Request Flow: MilestoneController.GetPetition() -> IMilestoneService.GetByIdAsync() -> IMilestoneRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; every check gets its label and canon from MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.GetByIdAsync().
        /// Response Details: Success with a PetitionDetailResult; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The petition.</param>
        /// <returns>ResultArgs containing the petition.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Enters a paper petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Petition (Formation Decisions group).
        /// Request Flow: MilestoneController.AddPetition() -> IMilestoneService.AddAsync() -> IMilestoneRepository.AddAsync().
        /// Validation Details: AddPetitionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.AddAsync().
        /// Response Details: Created "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddAsync(AddPetitionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the facts the canonical checks need.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Petition Details (Formation Decisions group).
        /// Request Flow: MilestoneController.SavePetitionDetails() -> IMilestoneService.SaveFactsAsync() -> IMilestoneRepository.SaveFactsAsync().
        /// Validation Details: PetitionFactsDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.SaveFactsAsync().
        /// Response Details: Success "Updated Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition and its facts.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveFactsAsync(PetitionFactsDTO input);

        /// <summary>
        /// Opens the vote on a petition.
        /// </summary>
        /// <remarks>
        /// Purpose: Open Voting (Formation Decisions group).
        /// Request Flow: MilestoneController.OpenPetitionVoting() -> IMilestoneService.OpenVotingAsync() -> IMilestoneRepository.OpenVotingAsync().
        /// Validation Details: PetitionRefDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 opens the vote; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.OpenVotingAsync().
        /// Response Details: Success "Voting Opened."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> OpenVotingAsync(PetitionRefDTO input);

        /// <summary>
        /// Records or replaces the caller's vote.
        /// </summary>
        /// <remarks>
        /// Purpose: Vote (Formators and Faculty).
        /// Request Flow: MilestoneController.VoteOnPetition() -> IMilestoneService.VoteAsync() -> IMilestoneRepository.VoteAsync().
        /// Validation Details: PetitionVoteDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the vote; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.VoteAsync().
        /// Response Details: Success "Vote Recorded."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition, the vote and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> VoteAsync(PetitionVoteDTO input);

        /// <summary>
        /// Records the recommendation and sends the petition to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Send To Sponsor (Formation Decisions group).
        /// Request Flow: MilestoneController.SendPetitionToSponsor() -> IMilestoneService.SendToSponsorAsync() -> IMilestoneRepository.SendToSponsorAsync().
        /// Validation Details: SendToSponsorDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the sending; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.SendToSponsorAsync().
        /// Response Details: Success "Sent To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition, the recommendation and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SendToSponsorAsync(SendToSponsorDTO input);

        /// <summary>
        /// Records the sponsor's decision.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Decision (Formation Decisions group).
        /// Request Flow: MilestoneController.RecordPetitionDecision() -> IMilestoneService.RecordDecisionAsync() -> IMilestoneRepository.RecordDecisionAsync().
        /// Validation Details: PetitionDecisionDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the decision; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.RecordDecisionAsync().
        /// Response Details: Success "Decision Recorded Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition and the decision.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordDecisionAsync(PetitionDecisionDTO input);

        /// <summary>
        /// Records the ceremony: the milestone is received.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Ceremony (Formation Decisions group).
        /// Request Flow: MilestoneController.RecordCeremony() -> IMilestoneService.RecordCeremonyAsync() -> IMilestoneRepository.RecordCeremonyAsync().
        /// Validation Details: CeremonyDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the ceremony; the negative outcomes map through MilestoneStatusMap.
        /// Service Interaction: Calls IMilestoneRepository.RecordCeremonyAsync().
        /// Response Details: Success "Ceremony Recorded Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The petition and the ceremony.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordCeremonyAsync(CeremonyDTO input);

        #endregion PUT Methods
    }
}
