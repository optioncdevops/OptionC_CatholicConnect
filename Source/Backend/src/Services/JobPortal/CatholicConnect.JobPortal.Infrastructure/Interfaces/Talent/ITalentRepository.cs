namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Talent
{
    /// <summary>
    /// Data access of the poster side of Talent Search and the invitations (phase JP7): JobPortal.usp_TalentSearch_Manage and the poster actions of
    /// usp_Invitation_Manage. The account is always UserContextData.UserId; the procedures derive the posting unit from it.
    /// </summary>
    public interface ITalentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the filters of Talent Search.
        /// </summary>
        /// <returns>The Result and the filters (null when refused).</returns>
        Task<TalentReadResult<TalentFiltersResult>> GetTalentFiltersAsync();

        /// <summary>
        /// Reads one page of the people in reach with the total count.
        /// </summary>
        /// <param name="query">The keywords, the filters, the sort and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        Task<TalentReadResult<PagedResult<TalentRowResult>>> SearchTalentAsync(TalentQueryDTO query);

        /// <summary>
        /// Reads the profile of one person in reach and records the opening.
        /// </summary>
        /// <param name="id">The person's account id.</param>
        /// <returns>The Result and the profile (null when refused).</returns>
        Task<TalentReadResult<TalentProfileResult>> GetTalentProfileAsync(int id);

        /// <summary>
        /// Reads the invite form of one person: the name and one page of the unit's Open jobs.
        /// </summary>
        /// <param name="query">The person, the title search and the paging.</param>
        /// <returns>The Result and the form (null when refused).</returns>
        Task<TalentReadResult<InviteJobsResult>> GetInviteJobsAsync(TalentInviteJobQueryDTO query);

        /// <summary>
        /// Reads one page of the unit's invitations with the total count.
        /// </summary>
        /// <param name="query">The job, the status, the search, the sort and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        Task<TalentReadResult<PagedResult<SentInvitationResult>>> GetSentInvitationsAsync(TalentSentInvitationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a person in reach to apply for an Open job of the unit.
        /// </summary>
        /// <param name="input">The person, the job and the note.</param>
        /// <returns>The new invitation id, or a TalentStatus code.</returns>
        Task<TalentResult> InviteToApplyAsync(InvitationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a Pending invitation of the unit.
        /// </summary>
        /// <param name="id">The invitation id.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        Task<TalentResult> WithdrawInvitationAsync(int id);

        #endregion PUT Methods
    }
}
