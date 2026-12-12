namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIFaq
{
    /// <summary>
    /// Dapper implementation of IAIFaqRepository: AIAssistant.usp_Faq_Manage ActionIds 1, 2, 4, 5, 6 and 7 and usp_Faq_Lookup ActionIds 1, 2 and 3. The staff user of a change is the signed-in user
    /// (UserContextData), never a value of the request. ActionId 3 of usp_Faq_Manage is reserved (an entry is retired, never deleted) and is never called. No try/catch, no logging, no SQL text,
    /// procedure name or parameter name written here.
    /// </summary>
    public class AIFaqRepository(IDapperHandler dapperHandler, UserContextData userContext): IAIFaqRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the FAQ entries and the total count by AIAssistant.usp_Faq_Manage ActionId 5 (one round trip, no answer text).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIFaqListResult>> GetAIFaqListAsync(AIFaqQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, query.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, query.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIFaq.Status, query.Status, DbType.Byte);
            parameters.Add(Params.AIFaq.NeedsReview, query.NeedsReview, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FaqManage, parameters, async grid => new PagedResult<AIFaqListResult>
            {
                Items = [.. await grid.ReadAsync<AIFaqListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one FAQ entry with its audit columns and its phrasings by AIAssistant.usp_Faq_Manage ActionId 4 (two result sets, one round trip).
        /// </summary>
        /// <param name="input">The entry identifier.</param>
        /// <returns>The entry, or null when it does not exist.</returns>
        public async Task<AIFaqResult?> GetAIFaqByIdAsync(AIFaqIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var entry = await dapperHandler.QueryMultipleAsync(StoredProcedure.FaqManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<AIFaqResult>();
                var phrases = await grid.ReadAsync<AIFaqPhraseResult>();
                row?.Phrases = [.. phrases];
                return row;
            }, CommandType.StoredProcedure);
            return entry;
        }

        /// <summary>
        /// Finds the Active entry that has a phrase with the key of the question by AIAssistant.usp_Faq_Lookup ActionId 1 (one index seek on the phrase key).
        /// </summary>
        /// <param name="input">The portal, page, language and key.</param>
        /// <returns>The entry, or null when there is none.</returns>
        public async Task<AIFaqAnswerResult?> FindAIFaqExactAsync(AIFaqLookupDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIFaq.PhraseKeyHex, input.PhraseKeyHex, DbType.AnsiStringFixedLength, size: AIFaqLimits.KeyHexLength);
            var found = await dapperHandler.QueryFirstOrDefaultAsync<AIFaqAnswerResult>(StoredProcedure.FaqLookup, parameters, CommandType.StoredProcedure);
            return found;
        }

        /// <summary>
        /// Reads the Active phrases of the portal, page and language for the keyword-overlap match by AIAssistant.usp_Faq_Lookup ActionId 2, at most the given number.
        /// </summary>
        /// <param name="input">The portal, page, language and the cap.</param>
        /// <returns>The candidate phrases.</returns>
        public async Task<List<AIFaqCandidateResult>> GetAIFaqCandidatesAsync(AIFaqLookupDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIFaq.MaxCandidates, input.MaxCandidates, DbType.Int32);
            var candidates = await dapperHandler.QueryAsync<AIFaqCandidateResult>(StoredProcedure.FaqLookup, parameters, CommandType.StoredProcedure);
            return [.. candidates];
        }

        /// <summary>
        /// Reads one Active entry of the portal and language by AIAssistant.usp_Faq_Lookup ActionId 3.
        /// </summary>
        /// <param name="input">The portal, language and entry.</param>
        /// <returns>The entry, or null when it is not Active or is not of this portal and language.</returns>
        public async Task<AIFaqAnswerResult?> GetAIFaqAnswerByIdAsync(AIFaqLookupDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var found = await dapperHandler.QueryFirstOrDefaultAsync<AIFaqAnswerResult>(StoredProcedure.FaqLookup, parameters, CommandType.StoredProcedure);
            return found;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a FAQ entry as a Draft with its phrases by AIAssistant.usp_Faq_Manage ActionId 1 (CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry with its key and phrase set.</param>
        /// <returns>The new entry identifier, or -1 unknown portal, -2 duplicate question, -3 phrase in use, -4 invalid phrase set.</returns>
        public async Task<AIIdResult> AddAIFaqAsync(AIFaqSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIFaq.QuestionText, input.QuestionText, DbType.String, size: AIFaqLimits.QuestionMaxLength);
            parameters.Add(Params.Common.QuestionKeyHex, input.QuestionKeyHex, DbType.AnsiStringFixedLength, size: AIFaqLimits.KeyHexLength);
            parameters.Add(Params.AIFaq.AnswerText, input.AnswerText, DbType.String, size: AIFaqLimits.AnswerMaxLength);
            parameters.Add(Params.AIFaq.EstimatedTokensSaved, input.EstimatedTokensSaved, DbType.Int32);
            parameters.Add(Params.AIFaq.PhrasesJson, CommonMethods.SerializeObject(input.Phrases), DbType.String, size: -1);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.FaqManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Records one answer from the FAQ by AIAssistant.usp_Faq_Manage ActionId 7: the hit counters of the entry and the usage row (Source 2, no tokens), in one transaction. The user is the portal
        /// user of the chat.
        /// </summary>
        /// <param name="input">The entry, the account, the user, the conversation, the latency and the estimated saved tokens.</param>
        /// <returns>The usage row, or -1 when the entry does not exist.</returns>
        public async Task<AIFaqHitResult> RecordAIFaqHitAsync(AIFaqHitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.Id, input.FaqId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.Common.LatencyMs, input.LatencyMs, DbType.Int32);
            parameters.Add(Params.AIFaq.SavedTokens, input.SavedTokens, DbType.Int64);
            var recorded = await dapperHandler.QuerySingleAsync<AIFaqHitResult>(StoredProcedure.FaqManage, parameters, CommandType.StoredProcedure);
            return recorded;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a FAQ entry and replaces its phrases by AIAssistant.usp_Faq_Manage ActionId 2 (UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry with its key and phrase set.</param>
        /// <returns>1, -1 no such entry, -2 duplicate question, -3 phrase in use, -4 invalid phrase set.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIFaqAsync(AIFaqSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIFaq.QuestionText, input.QuestionText, DbType.String, size: AIFaqLimits.QuestionMaxLength);
            parameters.Add(Params.Common.QuestionKeyHex, input.QuestionKeyHex, DbType.AnsiStringFixedLength, size: AIFaqLimits.KeyHexLength);
            parameters.Add(Params.AIFaq.AnswerText, input.AnswerText, DbType.String, size: AIFaqLimits.AnswerMaxLength);
            parameters.Add(Params.AIFaq.EstimatedTokensSaved, input.EstimatedTokensSaved, DbType.Int32);
            parameters.Add(Params.AIFaq.PhrasesJson, CommonMethods.SerializeObject(input.Phrases), DbType.String, size: -1);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.FaqManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        /// <summary>
        /// Sets the status of a FAQ entry by AIAssistant.usp_Faq_Manage ActionId 6 (UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry and the new status.</param>
        /// <returns>1, 0 when it already had the status, -1 no such entry, -2 an entry with no answer cannot be activated, -3 a phrase would be used by two entries.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIFaqStatusAsync(AIFaqStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AIFaq.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.FaqManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
