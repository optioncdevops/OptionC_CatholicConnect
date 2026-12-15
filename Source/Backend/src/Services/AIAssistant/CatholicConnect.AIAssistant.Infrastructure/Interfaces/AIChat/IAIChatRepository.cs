namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIChat
{
    /// <summary>
    /// Repository contract of the portal chat: the access check of a portal user, the rules and page packs, the published routes, the names of other organizations and the user's own
    /// conversations. Dapper through IDapperHandler only.
    /// </summary>
    public interface IAIChatRepository
    {
        #region GET Methods

        /// <summary>
        /// Resolves the access of the signed-in portal user with the full answer (account, key, provider, model).
        /// </summary>
        /// <param name="access">The diocese, parish and user of the verified token.</param>
        /// <returns>The first row of AIAssistant.usp_Access_Resolve, or null when there is none.</returns>
        Task<AIChatAccessResult?> ResolveChatAccessAsync(AIAssistantDTO access);

        /// <summary>
        /// Returns the models the signed-in user can pick (AIAssistant.usp_Chat_Manage ActionId 8).
        /// </summary>
        /// <param name="accountId">The account the access check resolved.</param>
        /// <returns>The models of every usable key of the account, smallest first, with the default flagged and the provider name.</returns>
        Task<List<AIChatModelResult>> GetChatModelListAsync(int accountId);
        /// <summary>
        /// Reads the Published page help of one page.
        /// </summary>
        /// <param name="input">The portal code and the route.</param>
        /// <returns>The pack, or null when the page is not in the Published catalog.</returns>
        Task<AIChatKnowledgeResult?> GetPagePackAsync(AIChatKnowledgeDTO input);

        /// <summary>
        /// Reads the rules pack of the active guardrail rules of one portal.
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The rules pack, or null when the procedure returns no row.</returns>
        Task<AIChatRulesPackResult?> GetRulesPackAsync(string portalCode);

        /// <summary>
        /// Reads the routes of the Published knowledge catalog of one portal.
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The routes, empty when there is no Published catalog.</returns>
        Task<List<string>> GetPublishedRoutesAsync(string portalCode);

        /// <summary>
        /// Reads the pages of the Published knowledge catalog that a navigation card is built for: the pages of the given routes, their parents and their add pages.
        /// </summary>
        /// <param name="input">The portal code and the comma list of routes.</param>
        /// <returns>The rows; empty when no route is a Published page.</returns>
        Task<List<AIChatNavigationRowResult>> GetNavigationPagesAsync(AIChatNavigationDTO input);

        /// <summary>
        /// Reads the number of the Published knowledge version of a portal.
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The version number; null when nothing is Published.</returns>
        Task<int?> GetPublishedVersionAsync(string portalCode);

        /// <summary>
        /// Reads every Published page of a portal with its titles in both languages, its purpose and its parent's titles, for the page finder.
        /// </summary>
        /// <param name="input">The portal code.</param>
        /// <returns>The pages, at most AIChatLimits.FinderMaxPages; empty when nothing is Published.</returns>
        Task<List<AIChatFinderPageResult>> GetFinderPagesAsync(AIChatFinderDTO input);

        /// <summary>
        /// Finds the names of other organizations that occur in a reply.
        /// </summary>
        /// <param name="input">The user's diocese and parish and the reply text.</param>
        /// <returns>The names found, at most 50.</returns>
        Task<List<string>> GetForeignTenantNamesAsync(AIChatForeignNamesDTO input);

        /// <summary>
        /// Reads one conversation of a user.
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The account the access check returned for the token.</param>
        /// <returns>The header, or null when the conversation does not exist, is not the user's or belongs to another account (another portal).</returns>
        Task<AIChatConversationResult?> GetConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId);

        /// <summary>
        /// Reads one page of the conversations of a user, newest first.
        /// </summary>
        /// <param name="query">The paging columns.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversations belong to.</param>
        /// <returns>One page with the total count.</returns>
        Task<PagedResult<AIChatConversationResult>> GetConversationListAsync(AIChatConversationQueryDTO query, int userId, int accountId);

        /// <summary>
        /// Reads the latest messages of a conversation of a user, oldest first.
        /// </summary>
        /// <param name="input">The conversation, the user and the number of messages.</param>
        /// <returns>The messages; empty when the conversation is not the user's.</returns>
        Task<List<AIChatMessageResult>> GetMessagesAsync(AIChatMessageStoreDTO input);

        /// <summary>
        /// Counts the model calls of today (UTC) of a user and of an account, for the per-day limits.
        /// </summary>
        /// <param name="accountId">The AI account.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <returns>The two counts; a FAQ answer is not counted.</returns>
        Task<AIChatDailyCountResult> GetDailyModelCallCountAsync(int accountId, int userId);

        /// <summary>
        /// Counts the answers from the FAQ that a user received today (UTC), for the per-day FAQ limit.
        /// </summary>
        /// <param name="userId">The signed-in user.</param>
        /// <returns>The count; one indexed read of the usage rows with Source FAQ.</returns>
        Task<AIChatDailyFaqCountResult> GetDailyFaqAnswerCountAsync(int userId);

        /// <summary>
        /// Reads the name of every organization (diocese, parish, congregation, congregation province, seminary) of the shared database that is not deleted and has at least 4 characters.
        /// </summary>
        /// <returns>The names, each once; the service keeps them in memory for a few minutes.</returns>
        Task<List<string>> GetAllTenantNamesAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts a conversation.
        /// </summary>
        /// <param name="input">The account, user, language and title.</param>
        /// <returns>The new conversation identifier.</returns>
        Task<AIChatIdResult> StartConversationAsync(AIChatStartDTO input);

        /// <summary>
        /// Adds a message to a conversation of the user.
        /// </summary>
        /// <param name="input">The conversation, user, role and text.</param>
        /// <returns>The new message identifier, or null when the conversation is not the user's.</returns>
        Task<AIChatIdResult> AddMessageAsync(AIChatMessageStoreDTO input);

        /// <summary>
        /// Renames a conversation of the user.
        /// </summary>
        /// <param name="input">The conversation and its new title.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        Task<AIChatAffectedResult> RenameConversationAsync(AIChatRenameDTO input, int userId, int accountId);

        /// <summary>
        /// Marks a conversation of the user as a favorite or takes the mark away by AIAssistant.usp_Chat_Manage ActionId 12.
        /// </summary>
        /// <param name="input">The conversation and the new state.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        Task<AIChatAffectedResult> SetConversationFavoriteAsync(AIChatFavoriteDTO input, int userId, int accountId);

        /// <summary>
        /// Removes a conversation from the history of the user (archives it).
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        Task<AIChatAffectedResult> ArchiveConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId);

        /// <summary>
        /// Saves the thumbs of the user for an answer of the user's own conversation (rating 0 removes it).
        /// </summary>
        /// <param name="input">The answer, the rating and the optional reason.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the answer is not an assistant message of the user's own conversation.</returns>
        Task<AIChatAffectedResult> SaveMessageFeedbackAsync(AIChatFeedbackDTO input, int userId, int accountId);

        /// <summary>
        /// Reads the question behind a rated answer of the user's own conversation (usp_Chat_Manage ActionId 13): the user message before the answer, the language, the page and what the answer was recorded with.
        /// </summary>
        /// <param name="messageId">The rated assistant message.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>The question and what the answer was recorded with, or null when the answer is not the user's own or no user message comes before it.</returns>
        Task<AIChatRatedQuestionResult?> GetRatedQuestionAsync(long messageId, int userId, int accountId);

        /// <summary>
        /// Records one blocked chat request as a security event by AIAssistant.usp_SecurityEvent_Manage ActionId 1 (the same user sending the same blocked text within a minute writes no second row).
        /// </summary>
        /// <param name="input">The portal, organization, user, role, category, severity and the first part of the message.</param>
        /// <returns>The new event, or Id 0 when it was a repeat.</returns>
        Task<AISecurityEventAddResult> AddSecurityEventAsync(AISecurityEventAddDTO input);

        #endregion POST Methods
    }
}
