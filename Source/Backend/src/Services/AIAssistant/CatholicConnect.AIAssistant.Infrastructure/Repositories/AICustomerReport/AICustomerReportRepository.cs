namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AICustomerReport
{
    /// <summary>
    /// Dapper implementation of IAICustomerReportRepository: AIAssistant.usp_CustomerReport_Manage ActionId 1. The date range reaches the procedure as a start and an exclusive end, so the service passes
    /// the day after the last day.
    /// </summary>
    public class AICustomerReportRepository(IDapperHandler dapperHandler): IAICustomerReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the customers, the total count and the totals of every matching customer by AIAssistant.usp_CustomerReport_Manage ActionId 1 (one round trip).
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page with the total count and the totals.</returns>
        public async Task<AICustomerReportPageResult> GetAICustomerReportAsync(AICustomerReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AIUsage.DateFrom, query.DateFrom, DbType.DateTime2);
            parameters.Add(Params.AIUsage.DateTo, query.DateTo, DbType.DateTime2);
            parameters.Add(Params.AICustomerReport.TenantType, query.TenantType, DbType.Byte);
            parameters.Add(Params.AICustomerReport.IsEnabled, query.IsEnabled, DbType.Boolean);
            parameters.Add(Params.AICustomerReport.UsageFilter, query.Usage, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomerReportManage, parameters, async grid => new AICustomerReportPageResult
            {
                Items = [.. await grid.ReadAsync<AICustomerReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                Totals = await grid.ReadSingleAsync<AICustomerReportTotalsResult>()
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
