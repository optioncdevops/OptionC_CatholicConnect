namespace CatholicConnect.Diocese.Application.Contracts.BishopMessage
{
    /// <summary>
    /// Service contract for the Bishop's message of the signed-in user's diocese.
    /// Acts as the business-logic layer between BishopMessageController and IBishopMessageRepository.
    /// </summary>
    public interface IBishopMessageService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Bishop's message of the diocese.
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

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: BishopMessageController.SaveMessage() -> IBishopMessageService.SaveMessageAsync() -> IBishopMessageRepository.SaveMessageAsync().
        /// Validation Details: BishopMessageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Saving inserts the first message and replaces the current one; saving the same text again succeeds.
        /// Repository Interaction: Calls IBishopMessageRepository.SaveMessageAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveMessageAsync(BishopMessageDTO input);

        #endregion PUT Methods
    }
}
