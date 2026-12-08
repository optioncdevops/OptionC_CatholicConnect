namespace CatholicConnect.JobPortal.Application.Contracts.Invitation
{
    /// <summary>
    /// The seeker's side of the invitations to apply (phase JP7, PHASE.md T5): My Invitations, Not Interested with an optional block of the employer, Blocked
    /// Employers and Unblock; always the signed-in Job Seeker's own.
    /// </summary>
    public interface IInvitationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitations the person received and marks the invitation notices read.
        /// </summary>
        /// <param name="query">Pending only or all, and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MyInvitationResult, or the refusal.</returns>
        Task<ResultArgs> GetMyInvitationsAsync(MyInvitationQueryDTO query);

        /// <summary>
        /// Returns one page of the employers the person blocked.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>ResultArgs with a PagedResult of BlockedEmployerResult, or the refusal.</returns>
        Task<ResultArgs> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers an invitation Not Interested, optionally blocking the employer.
        /// </summary>
        /// <param name="input">The invitation and the block choice.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeclineInvitationAsync(InvitationDeclineDTO input);

        /// <summary>
        /// Removes the person's block of an employer.
        /// </summary>
        /// <param name="input">The employer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UnblockEmployerAsync(EmployerBlockDTO input);

        #endregion PUT Methods
    }
}
