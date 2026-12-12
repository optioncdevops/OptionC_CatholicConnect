namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIUsage
{
    /// <summary>
    /// Dapper implementation of IAIUsageRepository: AIAssistant.usp_Usage_Manage ActionId 5 (usage page) and 6 (summary per account). The date range reaches the procedure as a start
    /// and an exclusive end, so the service passes the day after the last day.
    /// </summary>
    public class AIUsageRepository(IDapperHandler dapperHandler): IAIUsageRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the usage rows and the total count by AIAssistant.usp_Usage_Manage ActionId 5 (one round trip).
        /// </summary>
        /// <param name="query">The filters, the date range and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIUsageResult>> GetAIUsageListAsync(AIUsageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, query.AccountId, DbType.Int32);
            parameters.Add(Params.Common.ModelId, query.ModelId, DbType.Int32);
            parameters.Add(Params.Common.Outcome, query.Status, DbType.Byte);
            parameters.Add(Params.AIUsage.DateFrom, query.DateFrom, DbType.DateTime2);
            parameters.Add(Params.AIUsage.DateTo, query.DateTo, DbType.DateTime2);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.UsageManage, parameters, async grid => new PagedResult<AIUsageResult>
            {
                Items = [.. await grid.ReadAsync<AIUsageResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the usage per account, the total count and the totals of every matching account by AIAssistant.usp_Usage_Manage ActionId 6 (one round trip).
        /// </summary>
        /// <param name="query">The date range and the paging columns.</param>
        /// <returns>The page with the total count and the totals.</returns>
        public async Task<AIUsageSummaryPageResult> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.AIUsage.DateFrom, query.DateFrom, DbType.DateTime2);
            parameters.Add(Params.AIUsage.DateTo, query.DateTo, DbType.DateTime2);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.UsageManage, parameters, async grid => new AIUsageSummaryPageResult
            {
                Items = [.. await grid.ReadAsync<AIUsageSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                Totals = await grid.ReadSingleAsync<AIUsageTotalsResult>()
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
