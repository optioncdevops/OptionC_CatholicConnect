namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIFeedback
{
    /// <summary>
    /// Dapper implementation of IAIFeedbackRepository: AIAssistant.usp_Feedback_Manage ActionId 1 (summary), 2 (ratings list) and 3 (question list). The date range reaches the procedure as a start and
    /// an exclusive end, so the service passes the day after the last day.
    /// </summary>
    public class AIFeedbackRepository(IDapperHandler dapperHandler): IAIFeedbackRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the summary of the ratings by AIAssistant.usp_Feedback_Manage ActionId 1 (the totals row, then the thumbs of each portal, in one round trip).
        /// </summary>
        /// <param name="query">The date range and the filters.</param>
        /// <returns>The summary.</returns>
        public async Task<AIFeedbackSummaryResult> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AIUsage.DateFrom, query.DateFrom, DbType.DateTime2);
            parameters.Add(Params.AIUsage.DateTo, query.DateTo, DbType.DateTime2);
            parameters.Add(Params.AIFeedback.TenantType, query.TenantType, DbType.Byte);
            parameters.Add(Params.Common.PortalCode, query.Portal, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid =>
            {
                var totals = await grid.ReadSingleAsync<AIFeedbackSummaryResult>();
                totals.ByPortal = [.. await grid.ReadAsync<AIFeedbackPortalResult>()];
                return totals;
            }, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Returns one page of the ratings and the total count by AIAssistant.usp_Feedback_Manage ActionId 2 (one round trip).
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIFeedbackListResult>> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AIUsage.DateFrom, query.DateFrom, DbType.DateTime2);
            parameters.Add(Params.AIUsage.DateTo, query.DateTo, DbType.DateTime2);
            parameters.Add(Params.AIFeedback.Rating, query.Rating, DbType.Byte);
            parameters.Add(Params.AIFeedback.TenantType, query.TenantType, DbType.Byte);
            parameters.Add(Params.Common.PortalCode, query.Portal, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIFeedback.WithComment, query.WithComment, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid => new PagedResult<AIFeedbackListResult>
            {
                Items = [.. await grid.ReadAsync<AIFeedbackListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the questions the thumbs touched and the total count by AIAssistant.usp_Feedback_Manage ActionId 3 (one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIFeedbackQuestionResult>> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, query.Portal, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIFeedback.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid => new PagedResult<AIFeedbackQuestionResult>
            {
                Items = [.. await grid.ReadAsync<AIFeedbackQuestionResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
