namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AISecurity
{
    /// <summary>
    /// Dapper implementation of IAISecurityRepository: AIAssistant.usp_SecurityEvent_Manage ActionIds 2, 3 and 4. The reviewing staff user is the signed-in user (UserContextData), never a value of the
    /// request. ActionId 1 (record) is called by the chat repository. No try/catch, no logging, no SQL text, procedure name or parameter name written here.
    /// </summary>
    public class AISecurityRepository(IDapperHandler dapperHandler, UserContextData userContext): IAISecurityRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the blocked requests and the total count by AIAssistant.usp_SecurityEvent_Manage ActionId 2 (one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AISecurityEventListResult>> GetAISecurityEventListAsync(AISecurityEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AISecurity.FromDate, query.FromDate, DbType.DateTime2);
            parameters.Add(Params.AISecurity.ToDate, query.ToDate, DbType.DateTime2);
            parameters.Add(Params.AISecurity.Category, query.Category, DbType.Byte);
            parameters.Add(Params.AISecurity.Severity, query.Severity, DbType.Byte);
            parameters.Add(Params.Common.PortalCode, query.Portal, DbType.AnsiString, size: AISecurityLimits.PortalMaxLength);
            parameters.Add(Params.AISecurity.IsReviewed, query.IsReviewed, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SecurityEventManage, parameters, async grid => new PagedResult<AISecurityEventListResult>
            {
                Items = [.. await grid.ReadAsync<AISecurityEventListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the totals, the categories and the top users of the range by AIAssistant.usp_SecurityEvent_Manage ActionId 3 (three result sets, one round trip).
        /// </summary>
        /// <param name="query">The date range and the portal.</param>
        /// <returns>The summary.</returns>
        public async Task<AISecuritySummaryResult> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.AISecurity.FromDate, query.FromDate, DbType.DateTime2);
            parameters.Add(Params.AISecurity.ToDate, query.ToDate, DbType.DateTime2);
            parameters.Add(Params.Common.PortalCode, query.Portal, DbType.AnsiString, size: AISecurityLimits.PortalMaxLength);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.SecurityEventManage, parameters, async grid =>
            {
                var totals = await grid.ReadSingleAsync<AISecurityTotalsResult>();
                return new AISecuritySummaryResult
                {
                    Total = totals.Total,
                    Unreviewed = totals.Unreviewed,
                    High = totals.High,
                    Medium = totals.Medium,
                    Low = totals.Low,
                    ByCategory = [.. await grid.ReadAsync<AISecurityCategoryCountResult>()],
                    TopUsers = [.. await grid.ReadAsync<AISecurityTopUserResult>()]
                };
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a blocked request reviewed, or reopens it by AIAssistant.usp_SecurityEvent_Manage ActionId 4. The reviewer is the signed-in user.
        /// </summary>
        /// <param name="input">The event, the new state and the note.</param>
        /// <returns>RowsAffected 1 when changed, 0 when it already was in that state with the same note, -1 when the event does not exist.</returns>
        public async Task<AIRowsAffectedResult> ReviewAISecurityEventAsync(AISecurityReviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.AISecurity.IsReviewed, input.IsReviewed, DbType.Boolean);
            parameters.Add(Params.AISecurity.ReviewNote, input.Note, DbType.String, size: AISecurityLimits.NoteMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var reviewed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.SecurityEventManage, parameters, CommandType.StoredProcedure);
            return reviewed;
        }

        #endregion PUT Methods
    }
}
