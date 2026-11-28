namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreSalesReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreSalesReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreSale_Manage (ActionIds 12, 13 and 14) through IDapperHandler with the parish of UserContextData (the procedure scopes every row to the parish); only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class StoreSalesReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreSalesReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the daily sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Sales report and its export.
        /// Request Flow: IStoreSalesReportService.GetDailySalesAsync() -> IStoreSalesReportRepository.GetDailyAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per day the sales, discounts, tax, total, returns and net sales of the period, paged and sorted in SQL; the page, the count and the totals come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Twelve through IDapperHandler.QueryMultipleAsync (the page, the count, the totals).
        /// Response Details: A StoreDailySalesReportResult.
        /// </remarks>
        /// <param name="query">The paging, sort values and the period.</param>
        /// <returns>The page, the total count and the totals.</returns>
        public async Task<StoreDailySalesReportResult> GetDailyAsync(StoreDailySalesQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Twelve);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            StoreInventoryRepository.AddPaging(parameters, query);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid => new StoreDailySalesReportResult
            {
                Page = new PagedResult<StoreDailySalesRowResult>
                {
                    Items = [.. await grid.ReadAsync<StoreDailySalesRowResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                },
                Totals = await grid.ReadSingleAsync<StoreDailySalesTotalsResult>()
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Reads the item sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Sales report and its export.
        /// Request Flow: IStoreSalesReportService.GetItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per item the quantity sold, returned and net and the net amount of the period, filtered, searched, sorted and paged in SQL; the page, the count and the totals come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Thirteen through IDapperHandler.QueryMultipleAsync (the page, the count, the totals).
        /// Response Details: A StoreItemSalesReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the period and the category.</param>
        /// <returns>The page, the total count and the totals.</returns>
        public async Task<StoreItemSalesReportResult> GetItemsAsync(StoreItemSalesQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Thirteen);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            StoreInventoryRepository.AddPaging(parameters, query);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid => new StoreItemSalesReportResult
            {
                Page = new PagedResult<StoreItemSalesRowResult>
                {
                    Items = [.. await grid.ReadAsync<StoreItemSalesRowResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                },
                Totals = await grid.ReadSingleAsync<StoreItemSalesTotalsResult>()
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Reads the payment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Summary report and its export.
        /// Request Flow: IStoreSalesReportService.GetPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per payment method the payments, the amount received, the refunds and the net of the period (four rows, unpaged) and the totals.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Fourteen through IDapperHandler.QueryMultipleAsync (the rows, the totals).
        /// Response Details: A StorePaymentSummaryResult.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The rows and the totals.</returns>
        public async Task<StorePaymentSummaryResult> GetPaymentsAsync(StoreSalesPeriodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Fourteen);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid => new StorePaymentSummaryResult
            {
                Rows = [.. await grid.ReadAsync<StorePaymentMethodRowResult>()],
                Totals = await grid.ReadSingleAsync<StorePaymentTotalsResult>()
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
