namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIKnowledge
{
    /// <summary>
    /// Dapper implementation of IAIKnowledgeRepository: AIAssistant.usp_Knowledge_Manage ActionIds 1, 5, 7, 8, 10, 11, 12, 13, 14, 15, 16, 17 and 18 (script 028 added 15 to 18 and the version filter of 10 and 13), and the read-only AIAssistant.usp_Knowledge_Freshness ActionIds 1 and 2 (script 034).
    /// The staff user who creates, publishes, discards or edits is the signed-in user (UserContextData), never a value of the request. Every change writes its audit row inside the procedure.
    /// </summary>
    public class AIKnowledgeRepository(IDapperHandler dapperHandler, UserContextData userContext): IAIKnowledgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the knowledge versions and the total count by AIAssistant.usp_Knowledge_Manage ActionId 10 (one round trip).
        /// </summary>
        /// <param name="query">The portal, status and version filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIKnowledgeVersionResult>> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, query.VersionId, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIKnowledge.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid => new PagedResult<AIKnowledgeVersionResult>
            {
                Items = [.. await grid.ReadAsync<AIKnowledgeVersionResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the pages of a version and the total count by AIAssistant.usp_Knowledge_Manage ActionId 11 (one round trip, no pack text).
        /// </summary>
        /// <param name="query">The version, the parent filter and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIKnowledgePageResult>> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, query.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.ParentId, query.ParentId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid => new PagedResult<AIKnowledgePageResult>
            {
                Items = [.. await grid.ReadAsync<AIKnowledgePageResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of a version with its fields, actions, file rules and related pages by AIAssistant.usp_Knowledge_Manage ActionId 16 (five result sets, one round trip).
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The page with everything under it, or null when the version or the page does not exist.</returns>
        public async Task<AIKnowledgePageFullResult?> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Sixteen, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, key.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.PageCode, key.PageCode, DbType.String, size: AIKnowledgeLimits.CodeMaxLength);
            var full = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid =>
            {
                var page = await grid.ReadFirstOrDefaultAsync<AIKnowledgePageDetailResult>();
                var fields = await grid.ReadAsync<AIKnowledgeFieldResult>();
                var actions = await grid.ReadAsync<AIKnowledgeActionResult>();
                var files = await grid.ReadAsync<AIKnowledgeFileRuleResult>();
                var related = await grid.ReadAsync<AIKnowledgeRelatedPageResult>();
                return page is null ? null : new AIKnowledgePageFullResult { Page = page, Fields = [.. fields], Actions = [.. actions], FileRules = [.. files], RelatedPages = [.. related] };
            }, CommandType.StoredProcedure);
            return full;
        }

        /// <summary>
        /// Returns the differences between a version and the Published version of its portal by AIAssistant.usp_Knowledge_Manage ActionId 7 (the counts, one page of the changed pages and the total count in one round trip; a Draft is rendered first).
        /// </summary>
        /// <param name="query">The version and the paging columns.</param>
        /// <returns>The counts and the page of changed pages.</returns>
        public async Task<AIKnowledgeDiffResult> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, query.VersionId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var diff = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid => new AIKnowledgeDiffResult
            {
                Summary = await grid.ReadSingleAsync<AIKnowledgeDiffSummaryResult>(),
                Changes = new PagedResult<AIKnowledgeDiffItemResult>
                {
                    Items = [.. await grid.ReadAsync<AIKnowledgeDiffItemResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                }
            }, CommandType.StoredProcedure);
            return diff;
        }

        /// <summary>
        /// Returns the lines of the pack of one page that differ from the Published page by AIAssistant.usp_Knowledge_Manage ActionId 14.
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The added and removed lines.</returns>
        public async Task<List<AIKnowledgeLineResult>> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Fourteen, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, key.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.PageCode, key.PageCode, DbType.String, size: AIKnowledgeLimits.CodeMaxLength);
            var lines = await dapperHandler.QueryAsync<AIKnowledgeLineResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return [.. lines];
        }

        /// <summary>
        /// Returns one page of the glossary and the total count by AIAssistant.usp_Knowledge_Manage ActionId 13 (one round trip).
        /// </summary>
        /// <param name="query">The version or portal and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIKnowledgeTermResult>> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, query.VersionId, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid => new PagedResult<AIKnowledgeTermResult>
            {
                Items = [.. await grid.ReadAsync<AIKnowledgeTermResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the freshness summary of every active portal by AIAssistant.usp_Knowledge_Freshness ActionId 1 (read only, one round trip).
        /// </summary>
        /// <returns>One row per active portal.</returns>
        public async Task<List<AIKnowledgeFreshnessSummaryResult>> GetAIKnowledgeFreshnessAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var summary = await dapperHandler.QueryAsync<AIKnowledgeFreshnessSummaryResult>(StoredProcedure.KnowledgeFreshness, parameters, CommandType.StoredProcedure);
            return [.. summary];
        }

        /// <summary>
        /// Returns one page of the freshness findings and the total count by AIAssistant.usp_Knowledge_Freshness ActionId 2 (read only, one round trip).
        /// </summary>
        /// <param name="query">The portal and kind filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIKnowledgeFreshnessItemResult>> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIKnowledge.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeFreshness, parameters, async grid => new PagedResult<AIKnowledgeFreshnessItemResult>
            {
                Items = [.. await grid.ReadAsync<AIKnowledgeFreshnessItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Draft by AIAssistant.usp_Knowledge_Manage ActionId 1 (empty) or ActionId 15 (a copy of the Published version); the creator is the signed-in staff user.
        /// </summary>
        /// <param name="input">The portal, the build label and whether to copy the Published version.</param>
        /// <returns>The new version, or a negative identifier (-1 portal, -2 a Draft exists, -3 nothing to copy).</returns>
        public async Task<AIKnowledgeDraftResult> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, input.CopyPublished ? (int)DefaultNumber.Fifteen : (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIKnowledge.BuildLabel, input.BuildLabel, DbType.String, size: AIKnowledgeLimits.BuildLabelMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var draft = await dapperHandler.QuerySingleAsync<AIKnowledgeDraftResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return draft;
        }

        /// <summary>
        /// Adds or changes one glossary term of a Draft by AIAssistant.usp_Knowledge_Manage ActionId 5 (a one-element JSON array, nothing replaced).
        /// </summary>
        /// <param name="input">The Draft and the term.</param>
        /// <returns>The number of terms written, or -1 when the version is not a Draft.</returns>
        public async Task<AIRowsAffectedResult> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, input.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.Json, CommonMethods.SerializeObject(new[] { new { termEn = input.TermEn, termEs = input.TermEs, meaningEn = input.MeaningEn, meaningEs = input.MeaningEs, synonyms = input.Synonyms } }), DbType.String);
            parameters.Add(Params.AIKnowledge.ReplaceAll, false, DbType.Boolean);
            var saved = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Publishes a Draft by AIAssistant.usp_Knowledge_Manage ActionId 8 (one transaction; PublishedBy is the signed-in staff user). When the outcome is -3 the second result set lists the problems.
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>The published version, or a negative identifier with the problems that stopped it.</returns>
        public async Task<AIKnowledgePublishResult> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, input.VersionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var published = await dapperHandler.QueryMultipleAsync(StoredProcedure.KnowledgeManage, parameters, async grid =>
            {
                var head = await grid.ReadSingleAsync<AIKnowledgePublishResult>();
                if (head.Id == AIKnowledgeOutcome.HasProblems)
                {
                    head.Problems = [.. await grid.ReadAsync<AIKnowledgeProblemResult>()];
                }

                return head;
            }, CommandType.StoredProcedure);
            return published;
        }

        /// <summary>
        /// Discards a Draft by AIAssistant.usp_Knowledge_Manage ActionId 12 (ClosedBy is the signed-in staff user; the rows are kept).
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>1, or -1 when the version is not a Draft.</returns>
        public async Task<AIRowsAffectedResult> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, input.VersionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var discarded = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return discarded;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Edits the staff text of one page of a Draft by AIAssistant.usp_Knowledge_Manage ActionId 17 (the pack is rendered again; the audit row carries the signed-in staff user).
        /// </summary>
        /// <param name="input">The page and its new texts.</param>
        /// <returns>1, -1 when the version is not a Draft, -2 when the page does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seventeen, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, input.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.PageCode, input.PageCode, DbType.String, size: AIKnowledgeLimits.CodeMaxLength);
            parameters.Add(Params.AIKnowledge.TitleEs, input.TitleEs, DbType.String, size: AIKnowledgeLimits.TitleMaxLength);
            parameters.Add(Params.AIKnowledge.PurposeEn, input.PurposeEn, DbType.String, size: AIKnowledgeLimits.PurposeMaxLength);
            parameters.Add(Params.AIKnowledge.PurposeEs, input.PurposeEs, DbType.String, size: AIKnowledgeLimits.PurposeMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        /// <summary>
        /// Changes the sensitivity of one field of a Draft page by AIAssistant.usp_Knowledge_Manage ActionId 18 (the pack is rendered again; the audit row carries the signed-in staff user).
        /// </summary>
        /// <param name="input">The field and its new sensitivity.</param>
        /// <returns>1, 0 when it already had that value, -1 not a Draft, -2 no such page or field, -3 an invalid value.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eighteen, DbType.Int32);
            parameters.Add(Params.AIKnowledge.VersionId, input.VersionId, DbType.Int32);
            parameters.Add(Params.AIKnowledge.PageCode, input.PageCode, DbType.String, size: AIKnowledgeLimits.CodeMaxLength);
            parameters.Add(Params.AIKnowledge.FieldCode, input.FieldCode, DbType.String, size: AIKnowledgeLimits.CodeMaxLength);
            parameters.Add(Params.AIKnowledge.Sensitivity, input.Sensitivity, DbType.Byte);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.KnowledgeManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
