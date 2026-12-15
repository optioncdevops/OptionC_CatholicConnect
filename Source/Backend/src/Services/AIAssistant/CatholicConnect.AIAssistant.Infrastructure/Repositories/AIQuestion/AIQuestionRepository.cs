namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIQuestion
{
    /// <summary>
    /// Dapper implementation of IAIQuestionRepository: AIAssistant.usp_QuestionStat_Manage ActionIds 1, 2, 4, 5 and 6. The staff user of a change is the signed-in user (UserContextData), never a
    /// value of the request. ActionId 3 is reserved (a row is dismissed, never deleted) and is never called. No try/catch, no logging, no SQL text, procedure name or parameter name written here.
    /// </summary>
    public class AIQuestionRepository(IDapperHandler dapperHandler, UserContextData userContext): IAIQuestionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the asked questions and the total count by AIAssistant.usp_QuestionStat_Manage ActionId 5 (one round trip, no sample answer text).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIQuestionListResult>> GetAIQuestionListAsync(AIQuestionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, query.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, query.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.AIQuestion.NotPromoted, query.NotPromoted, DbType.Boolean);
            parameters.Add(Params.AIQuestion.IncludeDismissed, query.IncludeDismissed, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.QuestionStatManage, parameters, async grid => new PagedResult<AIQuestionListResult>
            {
                Items = [.. await grid.ReadAsync<AIQuestionListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one asked question with its sample answer by AIAssistant.usp_QuestionStat_Manage ActionId 4.
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The question, or null when it does not exist.</returns>
        public async Task<AIQuestionResult?> GetAIQuestionByIdAsync(AIQuestionIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            var question = await dapperHandler.QueryFirstOrDefaultAsync<AIQuestionResult>(StoredProcedure.QuestionStatManage, parameters, CommandType.StoredProcedure);
            return question;
        }

        /// <summary>
        /// Returns the questions the automatic FAQ job may turn into a FAQ entry by QueryText.AIQuestionAutoLearnCandidates: asked at least MinAskCount times, no entry yet, a sample held, most asked first, at most BatchSize rows.
        /// </summary>
        /// <param name="query">The fewest asks and the most rows.</param>
        /// <returns>The candidates with their samples; empty when there is none.</returns>
        public async Task<List<AIQuestionResult>> GetAIQuestionAutoLearnCandidatesAsync(AIQuestionAutoLearnQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.AIQuestion.MinAskCount, query.MinAskCount, DbType.Int64);
            parameters.Add(Params.AIQuestion.MinThumbsUp, query.MinThumbsUp, DbType.Int64);
            parameters.Add(Params.AIQuestion.BatchSize, query.BatchSize, DbType.Int32);
            var candidates = await dapperHandler.QueryAsync<AIQuestionResult>(QueryText.AIQuestionAutoLearnCandidates, parameters, CommandType.Text);
            return [.. candidates];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records one asked question by AIAssistant.usp_QuestionStat_Manage ActionId 1: the counters of its row and, when given, the samples. It passes no user, account or organization.
        /// </summary>
        /// <param name="input">The portal, page, language, key, samples and who answered.</param>
        /// <returns>The statistic row, or -1 when the key was not valid.</returns>
        public async Task<AIQuestionRecordResult> RecordAIQuestionAsync(AIQuestionRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.Common.QuestionKeyHex, input.QuestionKeyHex, DbType.AnsiStringFixedLength, size: AIFaqLimits.KeyHexLength);
            parameters.Add(Params.AIQuestion.SampleQuestion, input.SampleQuestion, DbType.String, size: AIFaqLimits.QuestionMaxLength);
            parameters.Add(Params.AIQuestion.SampleAnswer, input.SampleAnswer, DbType.String, size: AIFaqLimits.AnswerMaxLength);
            parameters.Add(Params.AIQuestion.SampleTokenSet, input.SampleTokenSet, DbType.String, size: AIFaqLimits.TokenSetMaxLength);
            parameters.Add(Params.AIQuestion.AnswerSource, input.AnswerSource, DbType.Byte);
            var recorded = await dapperHandler.QuerySingleAsync<AIQuestionRecordResult>(StoredProcedure.QuestionStatManage, parameters, CommandType.StoredProcedure);
            return recorded;
        }

        /// <summary>
        /// Records the rating of one answer by AIAssistant.usp_QuestionStat_Manage ActionId 7: moves the thumbs counters of the question statistic and of the FAQ entry the answer came from, and flags
        /// that entry for review on a thumbs down. The statistic row is never created here.
        /// </summary>
        /// <param name="input">The question key, the FAQ entry and the previous and new rating.</param>
        /// <returns>How many statistic rows and FAQ entries were changed, and whether the entry was flagged.</returns>
        public async Task<AIQuestionFeedbackResult> RecordAIQuestionFeedbackAsync(AIQuestionFeedbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.RoutePath, input.RoutePath, DbType.String, size: AIFaqLimits.RoutePathMaxLength);
            parameters.Add(Params.Common.Language, input.Language, DbType.AnsiString, size: AIFaqLimits.LanguageMaxLength);
            parameters.Add(Params.Common.QuestionKeyHex, input.QuestionKeyHex, DbType.AnsiStringFixedLength, size: AIFaqLimits.KeyHexLength);
            parameters.Add(Params.AIQuestion.FeedbackFaqId, input.FeedbackFaqId, DbType.Int32);
            parameters.Add(Params.AIQuestion.PreviousRating, input.PreviousRating, DbType.Byte);
            parameters.Add(Params.AIQuestion.Rating, input.Rating, DbType.Byte);
            var recorded = await dapperHandler.QuerySingleAsync<AIQuestionFeedbackResult>(StoredProcedure.QuestionStatManage, parameters, CommandType.StoredProcedure);
            return recorded;
        }

        /// <summary>
        /// Makes a Draft FAQ entry from an asked question and links it by AIAssistant.usp_QuestionStat_Manage ActionId 6 (CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The new FAQ entry identifier, or -1 no such row, -2 already promoted, -3 no sample question held, -4 duplicate question, -5 phrase in use.</returns>
        public async Task<AIIdResult> PromoteAIQuestionAsync(AIQuestionIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var promoted = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.QuestionStatManage, parameters, CommandType.StoredProcedure);
            return promoted;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Hides an asked question from the top list or shows it again by AIAssistant.usp_QuestionStat_Manage ActionId 2 (the staff user is the signed-in user). Nothing is deleted.
        /// </summary>
        /// <param name="input">The statistic identifier and the new state.</param>
        /// <returns>1, 0 when nothing changed, or -1 when the row does not exist.</returns>
        public async Task<AIRowsAffectedResult> DismissAIQuestionAsync(AIQuestionDismissDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.AIQuestion.IsDismissed, input.IsDismissed, DbType.Boolean);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.QuestionStatManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
