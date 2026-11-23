namespace CatholicConnect.Diocese.Application.Contracts.ParishNotification
{
    /// <summary>
    /// Service contract for the parish half of the Notification page of the signed-in user's diocese (owner decision O4: one notification page, two kinds of recipient).
    /// Acts as the business-logic layer between ParishNotificationController and IParishNotificationRepository.
    /// </summary>
    public interface IParishNotificationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish notifications of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The notification list (paged, sorted and searched on the server).
        /// Request Flow: ParishNotificationController.GetParishNotifications() -> IParishNotificationService.GetParishNotificationListAsync() -> IParishNotificationRepository.GetParishNotificationListAsync().
        /// Validation Details: ParishNotificationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search and sort are passed on as given (the validator owns the limits).
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationListAsync().
        /// Response Details: ResultArgs with a PagedResult of ParishNotificationSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishNotificationListAsync(ParishNotificationQueryDTO query);

        /// <summary>
        /// Returns one parish notification of the diocese with its text and its target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only dialog of a notification.
        /// Request Flow: ParishNotificationController.GetParishNotification() -> IParishNotificationService.GetParishNotificationByIdAsync() -> IParishNotificationRepository.GetParishNotificationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A notification of another diocese answers NotFound.
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationByIdAsync().
        /// Response Details: ResultArgs with a ParishNotificationResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>ResultArgs containing the notification.</returns>
        Task<ResultArgs> GetParishNotificationByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the notification form: the vicariates and the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate select and the parish picker of the form.
        /// Request Flow: ParishNotificationController.GetParishNotificationOptions() -> IParishNotificationService.GetParishNotificationOptionsAsync() -> IParishNotificationRepository.GetParishNotificationOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the bounded lists are returned whole.
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationOptionsAsync().
        /// Response Details: ResultArgs with the options, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetParishNotificationOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a notification to parishes of the diocese: every recipient user gets it in the Parish portal's header bell.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the send form.
        /// Request Flow: ParishNotificationController.SaveParishNotification() -> IParishNotificationService.AddParishNotificationAsync() -> IParishNotificationRepository.AddParishNotificationAsync().
        /// Validation Details: ParishNotificationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a vicariate or a parish outside the diocese and no matching recipient are UnprocessableEntity.
        /// Repository Interaction: Calls IParishNotificationRepository.AddParishNotificationAsync().
        /// Response Details: Created with the new id; UnAuthorized; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddParishNotificationAsync(ParishNotificationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a parish notification of the diocese and removes it from the recipients' bells.
        /// </summary>
        /// <remarks>
        /// Purpose: The cancel action of the list.
        /// Request Flow: ParishNotificationController.CancelParishNotification() -> IParishNotificationService.CancelParishNotificationAsync() -> IParishNotificationRepository.CancelParishNotificationAsync().
        /// Validation Details: ParishNotificationCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a notification cancelled before is Conflict.
        /// Repository Interaction: Calls IParishNotificationRepository.CancelParishNotificationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier of the notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelParishNotificationAsync(ParishNotificationCancelDTO input);

        #endregion PUT Methods
    }
}
