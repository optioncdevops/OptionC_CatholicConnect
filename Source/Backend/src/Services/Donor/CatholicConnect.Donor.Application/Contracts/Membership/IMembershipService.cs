namespace CatholicConnect.Donor.Application.Contracts.Membership
{
    /// <summary>
    /// Service contract of the signed-in donor's organisation view (legacy org-view: Referred Organization, Invited Organization).
    /// Acts as the business-logic layer between MembershipController and IMembershipRepository. The donor is always the user of the token.
    /// </summary>
    public interface IMembershipService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's referred organisations or open invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: The two tabs of Organization Details.
        /// Request Flow: MembershipController.GetList() -> IMembershipService.GetListAsync() -> IMembershipRepository.GetListAsync().
        /// Validation Details: MembershipQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own memberships.
        /// Repository Interaction: Calls IMembershipRepository.GetListAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the list.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(MembershipQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers the caller's own invitation to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Invited Organization.
        /// Request Flow: MembershipController.Respond() -> IMembershipService.RespondAsync() -> IMembershipRepository.RespondAsync().
        /// Validation Details: MembershipRespondDTOValidator ran before the action.
        /// Business Logic: Only the caller's own open invitation.
        /// Repository Interaction: Calls IMembershipRepository.RespondAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The invitation and the answer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RespondAsync(MembershipRespondDTO input);

        #endregion PUT Methods
    }
}
