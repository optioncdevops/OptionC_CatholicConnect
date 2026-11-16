namespace CatholicConnect.Donor.Infrastructure.Interfaces.InHand
{
    /// <summary>
    /// Repository interface of the in-hand donations of the Admin (Donor.usp_InHand_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by InHandService; the organisation and the user (the receiver) always come from the token (UserContextData).
    /// </summary>
    public interface IInHandRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the donors and the groups of the In Hand form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Name and Group Donors selects of the in-hand form and the donor / group filters of the donation lists.
        /// Request Flow: InHandService.GetFormDataAsync() -> IInHandRepository.GetPeopleAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Members with role 3 and access (membership and account not deleted); groups with at least one joined member.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId DefaultNumber.Two, two result sets.
        /// Response Details: The donors and the groups, by name.
        /// </remarks>
        /// <returns>The donors and the groups.</returns>
        Task<(List<InHandPersonResult> Donors, List<InHandGroupResult> Groups)> GetPeopleAsync();

        /// <summary>
        /// Returns the joined members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Member select.
        /// Request Flow: InHandService.GetGroupMembersAsync() -> IInHandRepository.GetGroupMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Null when the group is not one of the organisation's.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId DefaultNumber.Three, two result sets.
        /// Response Details: The members, or null.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members, or null.</returns>
        Task<List<InHandPersonResult>?> GetGroupMembersAsync(int groupId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an in-hand donation (and a new donor's account when needed) in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the In Hand Cash/Gift/Check form.
        /// Request Flow: InHandService.CreateAsync() -> IInHandRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran. The procedure checks every reference again.
        /// Business Logic: The item lines travel as the table type Donor.InKindLineList with their item ids.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row (Outcome, InHandId, DonorId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<InHandSaveResult> CreateAsync(InHandCreateDTO input);

        #endregion POST Methods
    }
}
