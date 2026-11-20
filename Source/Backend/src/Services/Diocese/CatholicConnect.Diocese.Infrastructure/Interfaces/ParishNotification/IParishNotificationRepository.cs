namespace CatholicConnect.Diocese.Infrastructure.Interfaces.ParishNotification
{
    /// <summary>
    /// Repository interface for the parish half of the Notification page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_ParishNotification_Manage calls used by ParishNotificationService; the diocese and the user come from UserContextData, never from a request.
    /// </summary>
    public interface IParishNotificationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish notifications of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the notification list.
        /// Request Flow: IParishNotificationService.GetParishNotificationListAsync() -> IParishNotificationRepository.GetParishNotificationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Three (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishNotificationSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishNotificationSummaryResult>> GetParishNotificationListAsync(ParishNotificationQueryDTO query);

        /// <summary>
        /// Reads one parish notification of the diocese with its text and its target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only dialog of a notification.
        /// Request Flow: IParishNotificationService.GetParishNotificationByIdAsync() -> IParishNotificationRepository.GetParishNotificationByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token, so a notification of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the row, then the parishes).
        /// Response Details: The notification, or null.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The notification or null.</returns>
        Task<ParishNotificationResult?> GetParishNotificationByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the notification form: the vicariates and the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate select and the parish picker of the form.
        /// Request Flow: IParishNotificationService.GetParishNotificationOptionsAsync() -> IParishNotificationRepository.GetParishNotificationOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token; both lists are bounded to one diocese and are returned whole.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The vicariates and the parishes, by name.
        /// </remarks>
        /// <returns>The options.</returns>
        Task<ParishNotificationOptionsResult> GetParishNotificationOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a notification to the parishes of the diocese: saves it and delivers one bell notification to every recipient user, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the send form.
        /// Request Flow: IParishNotificationService.AddParishNotificationAsync() -> IParishNotificationRepository.AddParishNotificationAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the vicariate, the parishes and the recipients.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy (the sender) and the chosen parishes as a JSON array.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.One (insert and deliver) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -2 (vicariate), -3 (parish), -4 (no recipient).
        /// </remarks>
        /// <param name="input">The values of the notification.</param>
        /// <returns>The new id or a negative code.</returns>
        Task<int> AddParishNotificationAsync(ParishNotificationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a parish notification of the diocese and removes it from the recipients' bells.
        /// </summary>
        /// <remarks>
        /// Purpose: The cancel action of the list.
        /// Request Flow: IParishNotificationService.CancelParishNotificationAsync() -> IParishNotificationRepository.CancelParishNotificationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token and the signed-in user as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Two (cancel) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or AlreadyCancelled.
        /// </remarks>
        /// <param name="input">The identifier of the notification.</param>
        /// <returns>The outcome.</returns>
        Task<ParishNotificationSaveStatus> CancelParishNotificationAsync(ParishNotificationCancelDTO input);

        #endregion PUT Methods
    }
}
