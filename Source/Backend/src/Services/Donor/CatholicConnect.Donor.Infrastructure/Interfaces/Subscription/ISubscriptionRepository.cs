namespace CatholicConnect.Donor.Infrastructure.Interfaces.Subscription
{
    /// <summary>
    /// Repository interface of the signed-in donor's subscriptions (Donor.usp_Subscription_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by SubscriptionService; the donor is always UserContextData.UserId, never an input, so only the
    ///   caller's own memberships and group rows are read or changed.
    /// </summary>
    public interface ISubscriptionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations and joined groups with their subscription.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page.
        /// Request Flow: SubscriptionService.GetListAsync() -> ISubscriptionRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account of the token.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.One, two result sets.
        /// Response Details: The organisations and the groups.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<SubscriptionListResult> GetListAsync();

        /// <summary>
        /// Returns the history of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of an organisation card.
        /// Request Flow: SubscriptionService.GetOrganizationHistoryAsync() -> ISubscriptionRepository.GetOrganizationHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only an accepted organisation of the caller.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.Two.
        /// Response Details: The history, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The history, or null.</returns>
        Task<SubscriptionHistoryResult?> GetOrganizationHistoryAsync(int organizationId);

        /// <summary>
        /// Returns the history of one of the caller's groups.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of a group card.
        /// Request Flow: SubscriptionService.GetGroupHistoryAsync() -> ISubscriptionRepository.GetGroupHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the caller's own member row.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.Three.
        /// Response Details: The history, or null.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The history, or null.</returns>
        Task<SubscriptionHistoryResult?> GetGroupHistoryAsync(int groupId);

        /// <summary>
        /// Returns the stored logo file name of one of the caller's organisations and whether it has a logo uploaded in the Acutis portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo of an organisation card.
        /// Request Flow: SubscriptionService.GetLogoAsync() -> ISubscriptionRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only an accepted organisation of the caller.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.Six (script 066).
        /// Response Details: The row (FileName null when Donor has no logo file, HasAcutisLogo), or null for an organisation that is not the caller's.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The logo row, or null.</returns>
        Task<SubscriptionLogoResult?> GetLogoFileNameAsync(int organizationId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the caller's subscription to one of his organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of an organisation card.
        /// Request Flow: SubscriptionService.SetOrganizationAsync() -> ISubscriptionRepository.SetOrganizationAsync() -> SQL Server.
        /// Validation Details: None; OrganizationSubscriptionDTOValidator ran before the action.
        /// Business Logic: The home row or the caller's accepted Ref rows.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.Four.
        /// Response Details: The outcome row (Outcome, OrganizationId).
        /// </remarks>
        /// <param name="input">The organisation and the new value.</param>
        /// <returns>The outcome.</returns>
        Task<SubscriptionSaveResult> SetOrganizationAsync(OrganizationSubscriptionDTO input);

        /// <summary>
        /// Sets the caller's subscription to a group he joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of a group card.
        /// Request Flow: SubscriptionService.SetGroupAsync() -> ISubscriptionRepository.SetGroupAsync() -> SQL Server.
        /// Validation Details: None; GroupSubscriptionDTOValidator ran before the action.
        /// Business Logic: The caller's own joined row.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId DefaultNumber.Five.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group and the new value.</param>
        /// <returns>The outcome.</returns>
        Task<SubscriptionSaveResult> SetGroupAsync(GroupSubscriptionDTO input);

        #endregion PUT Methods
    }
}
