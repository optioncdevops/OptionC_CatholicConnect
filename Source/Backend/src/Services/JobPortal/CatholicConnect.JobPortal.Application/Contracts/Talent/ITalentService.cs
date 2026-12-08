namespace CatholicConnect.JobPortal.Application.Contracts.Talent
{
    /// <summary>
    /// The poster's side of Talent Search and the invitations to apply (phase JP7, PHASE.md T1 to T4): the filters, the search, the profile of a person in reach,
    /// the invite form, the invite, Sent Invitations and the withdraw; always scoped to the posting unit of the signed-in account.
    /// </summary>
    public interface ITalentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the filters of Talent Search.
        /// </summary>
        /// <returns>ResultArgs with a TalentFiltersResult, or the refusal.</returns>
        Task<ResultArgs> GetTalentFiltersAsync();

        /// <summary>
        /// Returns one page of the Open to Work adults in the unit's reach.
        /// </summary>
        /// <param name="query">The keywords, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of TalentRowResult, or the refusal.</returns>
        Task<ResultArgs> SearchTalentAsync(TalentQueryDTO query);

        /// <summary>
        /// Returns the live profile of one person in reach, without contact details, and records the opening.
        /// </summary>
        /// <param name="id">The person's account id.</param>
        /// <returns>ResultArgs with a TalentProfileResult, or the refusal.</returns>
        Task<ResultArgs> GetTalentProfileAsync(int id);

        /// <summary>
        /// Returns the invite form of one person in reach: the name and one page of the unit's Open jobs with whether each can be chosen.
        /// </summary>
        /// <param name="query">The person, the title search and the paging.</param>
        /// <returns>ResultArgs with an InviteJobsResult, or the refusal.</returns>
        Task<ResultArgs> GetInviteJobsAsync(TalentInviteJobQueryDTO query);

        /// <summary>
        /// Returns one page of the unit's invitations.
        /// </summary>
        /// <param name="query">The job, the status, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of SentInvitationResult, or the refusal.</returns>
        Task<ResultArgs> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a person in reach to apply for an Open job of the unit.
        /// </summary>
        /// <param name="input">The person, the job and the note.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        Task<ResultArgs> InviteToApplyAsync(InvitationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a Pending invitation of the unit.
        /// </summary>
        /// <param name="id">The invitation id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> WithdrawInvitationAsync(int id);

        #endregion PUT Methods
    }
}
