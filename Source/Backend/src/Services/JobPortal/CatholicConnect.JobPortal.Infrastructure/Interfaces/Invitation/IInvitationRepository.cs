namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Invitation
{
    /// <summary>
    /// Data access of the seeker side of the invitations (phase JP7): the seeker actions of JobPortal.usp_Invitation_Manage. The account is always
    /// UserContextData.UserId.
    /// </summary>
    public interface IInvitationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the invitations the person received (and marks the invitation notices read).
        /// </summary>
        /// <param name="query">Pending only or all, and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        Task<TalentReadResult<PagedResult<MyInvitationResult>>> GetMyInvitationsAsync(MyInvitationQueryDTO query);

        /// <summary>
        /// Reads one page of the employers the person blocked.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        Task<TalentReadResult<PagedResult<BlockedEmployerResult>>> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers an invitation Not Interested, optionally blocking the employer.
        /// </summary>
        /// <param name="input">The invitation and the block choice.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        Task<TalentResult> DeclineInvitationAsync(InvitationDeclineDTO input);

        /// <summary>
        /// Removes the person's block of an employer.
        /// </summary>
        /// <param name="input">The employer.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        Task<TalentResult> UnblockEmployerAsync(EmployerBlockDTO input);

        #endregion PUT Methods
    }
}
