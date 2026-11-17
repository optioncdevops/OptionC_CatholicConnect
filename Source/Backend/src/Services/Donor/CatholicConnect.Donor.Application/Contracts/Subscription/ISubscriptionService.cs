namespace CatholicConnect.Donor.Application.Contracts.Subscription
{
    /// <summary>
    /// Service contract of the signed-in donor's subscriptions (legacy subscription page).
    /// Acts as the business-logic layer between SubscriptionController and ISubscriptionRepository. The donor is always the user of the token.
    /// </summary>
    public interface ISubscriptionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations and joined groups with their subscription.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page.
        /// Request Flow: SubscriptionController.GetList() -> ISubscriptionService.GetListAsync() -> ISubscriptionRepository.GetListAsync().
        /// Validation Details: None.
        /// Business Logic: The caller's own memberships and groups.
        /// Repository Interaction: Calls ISubscriptionRepository.GetListAsync().
        /// Response Details: ResultArgs with the lists, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the lists.</returns>
        Task<ResultArgs> GetListAsync();

        /// <summary>
        /// Returns the history of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of an organisation card.
        /// Request Flow: SubscriptionController.GetOrganizationHistory() -> ISubscriptionService.GetOrganizationHistoryAsync() -> ISubscriptionRepository.GetOrganizationHistoryAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetOrganizationHistoryAsync().
        /// Response Details: ResultArgs with the history, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the history.</returns>
        Task<ResultArgs> GetOrganizationHistoryAsync(int organizationId);

        /// <summary>
        /// Returns the history of one of the caller's groups.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of a group card.
        /// Request Flow: SubscriptionController.GetGroupHistory() -> ISubscriptionService.GetGroupHistoryAsync() -> ISubscriptionRepository.GetGroupHistoryAsync().
        /// Validation Details: None.
        /// Business Logic: A group without a row of the caller is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetGroupHistoryAsync().
        /// Response Details: ResultArgs with the history, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the history.</returns>
        Task<ResultArgs> GetGroupHistoryAsync(int groupId);

        /// <summary>
        /// Returns the logo of one of the caller's organisations as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo of an organisation card; the browser never receives a path.
        /// Request Flow: SubscriptionController.GetLogo() -> ISubscriptionService.GetLogoAsync() -> ISubscriptionRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation, no logo or a missing file is NotFound.
        /// Repository Interaction: Calls ISubscriptionRepository.GetLogoFileNameAsync().
        /// Response Details: ResultArgs with a FileDownloadResult, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetLogoAsync(int organizationId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the caller's subscription to one of his organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of an organisation card.
        /// Request Flow: SubscriptionController.SetOrganization() -> ISubscriptionService.SetOrganizationAsync() -> ISubscriptionRepository.SetOrganizationAsync().
        /// Validation Details: OrganizationSubscriptionDTOValidator ran before the action.
        /// Business Logic: The value sent is the new value.
        /// Repository Interaction: Calls ISubscriptionRepository.SetOrganizationAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The organisation and the new value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetOrganizationAsync(OrganizationSubscriptionDTO input);

        /// <summary>
        /// Sets the caller's subscription to a group he joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of a group card.
        /// Request Flow: SubscriptionController.SetGroup() -> ISubscriptionService.SetGroupAsync() -> ISubscriptionRepository.SetGroupAsync().
        /// Validation Details: GroupSubscriptionDTOValidator ran before the action.
        /// Business Logic: The value sent is the new value.
        /// Repository Interaction: Calls ISubscriptionRepository.SetGroupAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The group and the new value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetGroupAsync(GroupSubscriptionDTO input);

        #endregion PUT Methods
    }
}
