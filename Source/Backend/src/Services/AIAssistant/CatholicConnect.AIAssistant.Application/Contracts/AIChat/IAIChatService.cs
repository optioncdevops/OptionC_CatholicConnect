namespace CatholicConnect.AIAssistant.Application.Contracts.AIChat
{
    /// <summary>
    /// Service contract of the portal chat for Diocese and Parish users. The diocese, parish and user come only from the verified token (UserContextData); the chat never performs a write,
    /// it explains and links to pages of the published catalog.
    /// </summary>
    public interface IAIChatService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the conversations of the signed-in user, newest first.
        /// </summary>
        /// <param name="query">The paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIChatConversationResult.</returns>
        Task<ResultArgs> GetAIChatConversationListAsync(AIChatConversationQueryDTO query);

        /// <summary>
        /// Returns one conversation of the signed-in user with its latest messages.
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <returns>ResultArgs containing an AIChatConversationDetailResult, or NotFound.</returns>
        Task<ResultArgs> GetAIChatConversationByIdAsync(AIChatConversationKeyDTO key);

        /// <summary>
        /// Returns the models the signed-in user can pick for the chat, the account's default flagged.
        /// </summary>
        /// <returns>ResultArgs containing the list of AIChatModelResult.</returns>
        Task<ResultArgs> GetAIChatModelListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts an empty conversation for the signed-in user.
        /// </summary>
        /// <param name="input">The optional model the user wants to use; the body may be left out.</param>
        /// <returns>ResultArgs containing an AIChatStartResult.</returns>
        Task<ResultArgs> StartAIChatConversationAsync(AIChatStartConversationDTO? input);

        /// <summary>
        /// Sends one message through the access check, the packs, the provider and the rule engine, records the usage and stores the text.
        /// </summary>
        /// <param name="input">The conversation (or none), the message and the page route.</param>
        /// <returns>ResultArgs containing an AIChatReplyResult, or the refusal.</returns>
        Task<ResultArgs> SendAIChatMessageAsync(AIChatMessageDTO input);

        /// <summary>
        /// Renames one conversation of the signed-in user.
        /// </summary>
        /// <param name="input">The conversation and its new title.</param>
        /// <returns>ResultArgs with the status and message; NotFound when the conversation is not the user's.</returns>
        Task<ResultArgs> RenameAIChatConversationAsync(AIChatRenameDTO input);

        /// <summary>
        /// Marks one conversation of the signed-in user as a favorite or takes the mark away.
        /// </summary>
        /// <param name="input">The conversation and the new state.</param>
        /// <returns>ResultArgs with the status and message; NotFound when the conversation is not the user's.</returns>
        Task<ResultArgs> SetAIChatConversationFavoriteAsync(AIChatFavoriteDTO input);

        /// <summary>
        /// Removes one conversation from the history of the signed-in user.
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <returns>ResultArgs with the status and message; NotFound when the conversation is not the user's.</returns>
        Task<ResultArgs> ArchiveAIChatConversationAsync(AIChatConversationKeyDTO key);

        /// <summary>
        /// Saves the thumbs of the signed-in user for one answer of the assistant.
        /// </summary>
        /// <param name="input">The answer, the rating and the optional reason.</param>
        /// <returns>ResultArgs with the status and message; NotFound when the answer is not in the user's own conversation.</returns>
        Task<ResultArgs> SaveAIChatFeedbackAsync(AIChatFeedbackDTO input);

        #endregion POST Methods
    }
}
