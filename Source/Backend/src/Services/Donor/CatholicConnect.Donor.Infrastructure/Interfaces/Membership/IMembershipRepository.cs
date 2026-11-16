namespace CatholicConnect.Donor.Infrastructure.Interfaces.Membership
{
    /// <summary>
    /// Repository interface of the signed-in donor's organisation view (Donor.usp_Membership_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by MembershipService; the donor is always UserContextData.UserId, never an input.
    /// </summary>
    public interface IMembershipRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's referred organisations or open invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Organization and Invited Organization tabs.
        /// Request Flow: MembershipService.GetListAsync() -> IMembershipRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; MembershipQueryDTOValidator ran before the action.
        /// Business Logic: The status text is passed as @Status 1 (Referred) or 2 (Invited); paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Membership_Manage ActionId DefaultNumber.One, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the list.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<MembershipResult>> GetListAsync(MembershipQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers the caller's own invitation to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Invited Organization.
        /// Request Flow: MembershipService.RespondAsync() -> IMembershipRepository.RespondAsync() -> SQL Server.
        /// Validation Details: None; MembershipRespondDTOValidator ran before the action.
        /// Business Logic: Only a Ref row of the caller that is not accepted.
        /// Repository Interaction: Donor.usp_Membership_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome row (Outcome, MembershipId).
        /// </remarks>
        /// <param name="input">The invitation and the answer.</param>
        /// <returns>The outcome.</returns>
        Task<MembershipSaveResult> RespondAsync(MembershipRespondDTO input);

        #endregion PUT Methods
    }
}
