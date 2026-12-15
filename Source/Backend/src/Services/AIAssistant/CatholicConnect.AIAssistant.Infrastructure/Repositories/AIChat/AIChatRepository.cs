namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIChat
{
    /// <summary>
    /// Dapper implementation of IAIChatRepository. Calls AIAssistant.usp_Access_Resolve, usp_Knowledge_Manage (ActionId 9), usp_Guardrail_Manage (ActionId 7), usp_Chat_Manage, usp_SecurityEvent_Manage (ActionId 1) and four
    /// statements of QueryText. No try/catch, no logging, no SQL text, procedure name or parameter name written here.
    /// </summary>
    public class AIChatRepository(IDapperHandler dapperHandler): IAIChatRepository
    {
        #region GET Methods

        /// <summary>
        /// Resolves the access of the signed-in portal user with the full answer by AIAssistant.usp_Access_Resolve (the first result set; the budgets are not read).
        /// </summary>
        /// <param name="access">The diocese, parish and user of the verified token.</param>
        /// <returns>The first row, or null when there is none.</returns>
        public async Task<AIChatAccessResult?> ResolveChatAccessAsync(AIAssistantDTO access)
        {
            ArgumentNullException.ThrowIfNull(access);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, access.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, access.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, access.UserId, DbType.Int32);
            parameters.Add(Params.AIChat.RequestedModelId, access.RequestedModelId, DbType.Int32);
            var resolved = await dapperHandler.QueryFirstOrDefaultAsync<AIChatAccessResult>(StoredProcedure.AccessResolve, parameters, CommandType.StoredProcedure);
            return resolved;
        }

        /// <summary>
        /// Returns the models the signed-in user can pick by AIAssistant.usp_Chat_Manage ActionId 8 (at most 20 rows): the models of every usable key of the account, each with its provider name. The account is the value usp_Access_Resolve answered, never a request value.
        /// </summary>
        /// <param name="accountId">The account the access check resolved.</param>
        /// <returns>The models of every usable key of the account, smallest first, with the default flagged and the provider name.</returns>
        public async Task<List<AIChatModelResult>> GetChatModelListAsync(int accountId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            var models = await dapperHandler.QueryAsync<AIChatModelResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return [.. models];
        }
        /// <summary>
        /// Reads the Published page help of one page by AIAssistant.usp_Knowledge_Manage ActionId 9 (never a Draft).
        /// </summary>
        /// <param name="input">The portal code and the route.</param>
        /// <returns>The pack, or null when the page is not in the Published catalog.</returns>
        public async Task<AIChatKnowledgeResult?> GetPagePackAsync(AIChatKnowledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIChatLimits.RoutePathMaxLength);
            var pack = await dapperHandler.QueryFirstOrDefaultAsync<AIChatKnowledgeResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return pack;
        }

        /// <summary>
        /// Reads the rules pack of the active guardrail rules of one portal by AIAssistant.usp_Guardrail_Manage ActionId 7.
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The rules pack, or null when the procedure returns no row.</returns>
        public async Task<AIChatRulesPackResult?> GetRulesPackAsync(string portalCode)
        {
            ArgumentException.ThrowIfNullOrEmpty(portalCode);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.PortalScope, portalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            var pack = await dapperHandler.QueryFirstOrDefaultAsync<AIChatRulesPackResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return pack;
        }

        /// <summary>
        /// Reads the routes of the Published knowledge catalog of one portal (QueryText.AIChatPublishedRoutes).
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The routes.</returns>
        public async Task<List<string>> GetPublishedRoutesAsync(string portalCode)
        {
            ArgumentException.ThrowIfNullOrEmpty(portalCode);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, portalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            var routes = await dapperHandler.QueryAsync<AIChatRouteResult>(QueryText.AIChatPublishedRoutes, parameters);
            return [.. routes.Select(route => route.RoutePath)];
        }

        /// <summary>
        /// Reads the pages a navigation card is built for (QueryText.AIChatNavigationPages).
        /// </summary>
        /// <param name="input">The portal code and the comma list of routes.</param>
        /// <returns>The rows of the pages, their parents and their add pages.</returns>
        public async Task<List<AIChatNavigationRowResult>> GetNavigationPagesAsync(AIChatNavigationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIChat.Routes, input.Routes, DbType.String, size: AIChatLimits.NavigationRoutesMaxLength);
            var rows = await dapperHandler.QueryAsync<AIChatNavigationRowResult>(QueryText.AIChatNavigationPages, parameters);
            return [.. rows];
        }

        /// <summary>
        /// Reads the number of the Published knowledge version of a portal (QueryText.AIChatPublishedVersion).
        /// </summary>
        /// <param name="portalCode">The portal code, diocese or parish.</param>
        /// <returns>The version number; null when nothing is Published.</returns>
        public async Task<int?> GetPublishedVersionAsync(string portalCode)
        {
            ArgumentException.ThrowIfNullOrEmpty(portalCode);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, portalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            int? version = await dapperHandler.ExecuteScalarAsync<int?>(QueryText.AIChatPublishedVersion, parameters);
            return version;
        }

        /// <summary>
        /// Reads every Published page of a portal for the page finder (QueryText.AIChatFinderPages, at most AIChatLimits.FinderMaxPages rows).
        /// </summary>
        /// <param name="input">The portal code.</param>
        /// <returns>The pages; empty when nothing is Published.</returns>
        public async Task<List<AIChatFinderPageResult>> GetFinderPagesAsync(AIChatFinderDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.String, size: AIChatLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIChat.MaxRows, AIChatLimits.FinderMaxPages, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<AIChatFinderPageResult>(QueryText.AIChatFinderPages, parameters);
            return [.. rows];
        }

        /// <summary>
        /// Finds the names of other organizations that occur in a reply (QueryText.AIChatForeignTenantNames).
        /// </summary>
        /// <param name="input">The user's diocese and parish and the reply text.</param>
        /// <returns>The names found.</returns>
        public async Task<List<string>> GetForeignTenantNamesAsync(AIChatForeignNamesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.AIChat.ReplyText, input.ReplyText, DbType.String, size: -1);
            var names = await dapperHandler.QueryAsync<AIChatNameResult>(QueryText.AIChatForeignTenantNames, parameters);
            return [.. names.Select(name => name.Name)];
        }

        /// <summary>
        /// Reads one conversation of a user (QueryText.AIChatConversationOwned: the owner and the account are part of the predicate).
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The account the access check returned for the token.</param>
        /// <returns>The header, or null when the conversation is not the user's or belongs to another account.</returns>
        public async Task<AIChatConversationResult?> GetConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Id, key.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            var conversation = await dapperHandler.QueryFirstOrDefaultAsync<AIChatConversationResult>(QueryText.AIChatConversationOwned, parameters);
            return conversation;
        }

        /// <summary>
        /// Reads one page of the conversations of a user by AIAssistant.usp_Chat_Manage ActionId 5 (newest first, then the total count).
        /// </summary>
        /// <param name="query">The paging columns.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversations belong to.</param>
        /// <returns>One page with the total count.</returns>
        public async Task<PagedResult<AIChatConversationResult>> GetConversationListAsync(AIChatConversationQueryDTO query, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: AIChatLimits.TitleMaxLength);
            parameters.Add(Params.AIChat.FavoritesOnly, query.FavoritesOnly, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChatManage, parameters, async grid => new PagedResult<AIChatConversationResult>
            {
                Items = [.. await grid.ReadAsync<AIChatConversationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the latest messages of a conversation of a user by AIAssistant.usp_Chat_Manage ActionId 4, oldest first.
        /// </summary>
        /// <param name="input">The conversation, the user and the number of messages.</param>
        /// <returns>The messages; empty when the conversation is not the user's.</returns>
        public async Task<List<AIChatMessageResult>> GetMessagesAsync(AIChatMessageStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageSize, input.Count, DbType.Int32);
            var messages = await dapperHandler.QueryAsync<AIChatMessageResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return [.. messages];
        }

        /// <summary>
        /// Counts the model calls of today (UTC) of a user and of an account by AIAssistant.usp_Chat_Manage ActionId 6 (two index seeks, one row).
        /// </summary>
        /// <param name="accountId">The AI account.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <returns>The two counts; a FAQ answer is not counted.</returns>
        public async Task<AIChatDailyCountResult> GetDailyModelCallCountAsync(int accountId, int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var counts = await dapperHandler.QuerySingleAsync<AIChatDailyCountResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return counts;
        }

        /// <summary>
        /// Counts the answers from the FAQ that a user received today (UTC) by AIAssistant.usp_Chat_Manage ActionId 7 (one index seek on the usage rows of the user).
        /// </summary>
        /// <param name="userId">The signed-in user.</param>
        /// <returns>The count.</returns>
        public async Task<AIChatDailyFaqCountResult> GetDailyFaqAnswerCountAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var count = await dapperHandler.QuerySingleAsync<AIChatDailyFaqCountResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return count;
        }

        /// <summary>
        /// Reads the name of every organization of the shared database (QueryText.AIChatAllTenantNames): no parameter, a few thousand rows.
        /// </summary>
        /// <returns>The names, each once.</returns>
        public async Task<List<string>> GetAllTenantNamesAsync()
        {
            var names = await dapperHandler.QueryAsync<AIChatNameResult>(QueryText.AIChatAllTenantNames);
            return [.. names.Select(name => name.Name)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts a conversation by AIAssistant.usp_Chat_Manage ActionId 1.
        /// </summary>
        /// <param name="input">The account, user, language and title.</param>
        /// <returns>The new conversation identifier.</returns>
        public async Task<AIChatIdResult> StartConversationAsync(AIChatStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.Language, input.Language, DbType.String, size: AIChatLimits.LanguageMaxLength);
            parameters.Add(Params.AIChat.Title, input.Title, DbType.String, size: AIChatLimits.TitleMaxLength);
            var started = await dapperHandler.QuerySingleAsync<AIChatIdResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return started;
        }

        /// <summary>
        /// Adds a message to a conversation of the user by AIAssistant.usp_Chat_Manage ActionId 2.
        /// </summary>
        /// <param name="input">The conversation, user, role and text.</param>
        /// <returns>The new message identifier, or null when the conversation is not the user's.</returns>
        public async Task<AIChatIdResult> AddMessageAsync(AIChatMessageStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AIChat.Role, input.Role, DbType.Byte);
            parameters.Add(Params.AIChat.Content, input.Content, DbType.String, size: -1);
            parameters.Add(Params.AIChat.ChoicesJson, input.ChoicesJson, DbType.String, size: -1);
            parameters.Add(Params.AIChat.ExtrasJson, input.ExtrasJson, DbType.String, size: -1);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.AIChat.FaqEntryId, input.FaqEntryId, DbType.Int32);
            parameters.Add(Params.AIChat.QuestionTracked, input.QuestionTracked, DbType.Boolean);
            var added = await dapperHandler.QuerySingleAsync<AIChatIdResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return added;
        }

        /// <summary>
        /// Marks a conversation of the user as a favorite or takes the mark away by AIAssistant.usp_Chat_Manage ActionId 12.
        /// </summary>
        /// <param name="input">The conversation and the new state.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        public async Task<AIChatAffectedResult> SetConversationFavoriteAsync(AIChatFavoriteDTO input, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            parameters.Add(Params.AIChat.IsFavorite, input.IsFavorite, DbType.Boolean);
            var changed = await dapperHandler.QuerySingleAsync<AIChatAffectedResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return changed;
        }

        /// <summary>
        /// Renames a conversation of the user by AIAssistant.usp_Chat_Manage ActionId 9.
        /// </summary>
        /// <param name="input">The conversation and its new title.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        public async Task<AIChatAffectedResult> RenameConversationAsync(AIChatRenameDTO input, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            parameters.Add(Params.AIChat.Title, input.Title.Trim(), DbType.String, size: AIChatLimits.TitleMaxLength);
            var renamed = await dapperHandler.QuerySingleAsync<AIChatAffectedResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return renamed;
        }

        /// <summary>
        /// Removes a conversation from the history of the user (archives it) by AIAssistant.usp_Chat_Manage ActionId 10.
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the conversation is not the user's.</returns>
        public async Task<AIChatAffectedResult> ArchiveConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, key.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            var archived = await dapperHandler.QuerySingleAsync<AIChatAffectedResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return archived;
        }

        /// <summary>
        /// Saves the thumbs of the user for an answer of the user's own conversation by AIAssistant.usp_Chat_Manage ActionId 11 (rating 0 removes it).
        /// </summary>
        /// <param name="input">The answer, the rating and the optional reason.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>Affected 1, or 0 when the answer is not an assistant message of the user's own conversation.</returns>
        public async Task<AIChatAffectedResult> SaveMessageFeedbackAsync(AIChatFeedbackDTO input, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.AIChat.MessageId, input.MessageId, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            parameters.Add(Params.AIChat.Rating, input.Rating, DbType.Byte);
            parameters.Add(Params.AIChat.Title, string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(), DbType.String, size: AIChatLimits.FeedbackCommentMaxLength);
            var saved = await dapperHandler.QuerySingleAsync<AIChatAffectedResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Reads the question behind a rated answer of the user's own conversation by AIAssistant.usp_Chat_Manage ActionId 13.
        /// </summary>
        /// <param name="messageId">The rated assistant message.</param>
        /// <param name="userId">The signed-in user.</param>
        /// <param name="accountId">The AI account the conversation belongs to.</param>
        /// <returns>The question and what the answer was recorded with, or null when the answer is not the user's own or no user message comes before it.</returns>
        public async Task<AIChatRatedQuestionResult?> GetRatedQuestionAsync(long messageId, int userId, int accountId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.AIChat.MessageId, messageId, DbType.Int64);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, accountId, DbType.Int32);
            var rated = await dapperHandler.QueryFirstOrDefaultAsync<AIChatRatedQuestionResult>(StoredProcedure.ChatManage, parameters, CommandType.StoredProcedure);
            return rated;
        }

        /// <summary>
        /// Records one blocked chat request as a security event by AIAssistant.usp_SecurityEvent_Manage ActionId 1.
        /// </summary>
        /// <param name="input">The portal, organization, user, role, category, severity and the first part of the message.</param>
        /// <returns>The new event, or Id 0 when it was a repeat.</returns>
        public async Task<AISecurityEventAddResult> AddSecurityEventAsync(AISecurityEventAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.Portal, DbType.AnsiString, size: AISecurityLimits.PortalMaxLength);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AISecurity.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.AISecurity.Category, input.Category, DbType.Byte);
            parameters.Add(Params.AISecurity.Severity, input.Severity, DbType.Byte);
            parameters.Add(Params.AISecurity.MessageExcerpt, input.MessageExcerpt, DbType.String, size: AISecurityLimits.ExcerptMaxLength);
            var added = await dapperHandler.QuerySingleAsync<AISecurityEventAddResult>(StoredProcedure.SecurityEventManage, parameters, CommandType.StoredProcedure);
            return added;
        }

        #endregion POST Methods
    }
}
