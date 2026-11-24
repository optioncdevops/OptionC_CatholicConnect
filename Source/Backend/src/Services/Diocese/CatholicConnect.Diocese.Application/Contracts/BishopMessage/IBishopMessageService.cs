namespace CatholicConnect.Diocese.Application.Contracts.BishopMessage
{
    /// <summary>
    /// Service contract for the Bishop's message of the signed-in user's diocese and its version history.
    /// Acts as the business-logic layer between BishopMessageController and IBishopMessageRepository.
    /// </summary>
    public interface IBishopMessageService
    {
        #region GET Methods
        /// <summary>
        /// Returns the Bishop's message of the diocese with its current version.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: BishopMessageController.GetMessage() -> IBishopMessageService.GetMessageAsync() -> IBishopMessageRepository.GetMessageAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese with no message yet is a normal answer: an empty message, not NotFound.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageAsync().
        /// Response Details: ResultArgs with a BishopMessageResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the message.</returns>
        Task<ResultArgs> GetMessageAsync();

        /// <summary>
        /// Returns one page of the version history of the Bishop's message, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message History table.
        /// Request Flow: BishopMessageController.GetMessageHistory() -> IBishopMessageService.GetMessageHistoryAsync() -> IBishopMessageRepository.GetMessageHistoryAsync().
        /// Validation Details: BishopMessageHistoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token; the page, search and filters are applied in SQL as they arrive.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageHistoryAsync().
        /// Response Details: ResultArgs with a PagedResult of BishopMessageVersionRowResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMessageHistoryAsync(BishopMessageHistoryQueryDTO query);

        /// <summary>
        /// Returns one saved version of the Bishop's message with its text.
        /// </summary>
        /// <remarks>
        /// Purpose: View a version and compare two versions.
        /// Request Flow: BishopMessageController.GetMessageVersion() -> IBishopMessageService.GetMessageVersionAsync() -> IBishopMessageRepository.GetMessageVersionAsync().
        /// Validation Details: BishopMessageVersionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token, so a version of another diocese is NoRecordFound.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageVersionAsync().
        /// Response Details: ResultArgs with a BishopMessageVersionResult, NoRecordFound, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">The version number.</param>
        /// <returns>ResultArgs containing the version.</returns>
        Task<ResultArgs> GetMessageVersionAsync(BishopMessageVersionQueryDTO query);
        #endregion GET Methods

        #region PUT Methods
        /// <summary>
        /// Saves the Bishop's message of the diocese and records a version when the text changed.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: BishopMessageController.SaveMessage() -> IBishopMessageService.SaveMessageAsync() -> IBishopMessageRepository.SaveMessageAsync().
        /// Validation Details: BishopMessageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The text is sanitised; the change summary is worked out from the real difference in words between the current and the new text; saving the same text writes no new version; a newer version than the caller saw is a conflict.
        /// Repository Interaction: Calls IBishopMessageRepository.GetMessageAsync() and IBishopMessageRepository.SaveMessageAsync().
        /// Response Details: Success with "Saved Successfully."; Conflict; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveMessageAsync(BishopMessageDTO input);

        /// <summary>
        /// Restores a saved version of the Bishop's message as a new version.
        /// </summary>
        /// <remarks>
        /// Purpose: Restore a version from the Message History.
        /// Request Flow: BishopMessageController.RestoreMessageVersion() -> IBishopMessageService.RestoreMessageVersionAsync() -> IBishopMessageRepository.RestoreMessageVersionAsync().
        /// Validation Details: BishopMessageRestoreDTOValidator ran before the action; FeatureAccessFilter checked the Write right; the request must carry a user.
        /// Business Logic: Restoring never deletes history; it writes a new version of type Restored that names its source; a version that is already current changes nothing; a newer version than the caller saw is a conflict.
        /// Repository Interaction: Calls IBishopMessageRepository.RestoreMessageVersionAsync().
        /// Response Details: Success with "Restored Successfully."; NoRecordFound; Conflict; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The version to restore and the current version the caller saw.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RestoreMessageVersionAsync(BishopMessageRestoreDTO input);
        #endregion PUT Methods
    }
}
