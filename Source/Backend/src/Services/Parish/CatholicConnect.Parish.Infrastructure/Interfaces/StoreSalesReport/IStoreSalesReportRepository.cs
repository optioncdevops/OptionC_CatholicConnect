namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreSalesReport
{
    /// <summary>
    /// Data-access contract of the financial reports of the Virtual Store (feature 122) for the Parish microservice: the daily sales, the item sales and the payment summary of a
    /// period of parish-local days. Every call is scoped to the parish of UserContextData.
    /// </summary>
    public interface IStoreSalesReportRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Twelve.
        /// Response Details: A StoreDailySalesReportResult.
        /// </remarks>
        /// <param name="query">The paging, sort values and the period.</param>
        /// <returns>The page, the total count and the totals.</returns>
        Task<StoreDailySalesReportResult> GetDailyAsync(StoreDailySalesQueryDTO query);

        /// <summary>
        /// Reads the item sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Sales report and its export.
        /// Request Flow: IStoreSalesReportService.GetItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per item the quantity sold, returned and net and the net amount of the period, filtered, searched, sorted and paged in SQL; the page, the count and the totals come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Thirteen.
        /// Response Details: A StoreItemSalesReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the period and the category.</param>
        /// <returns>The page, the total count and the totals.</returns>
        Task<StoreItemSalesReportResult> GetItemsAsync(StoreItemSalesQueryDTO query);

        /// <summary>
        /// Reads the payment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Summary report and its export.
        /// Request Flow: IStoreSalesReportService.GetPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per payment method the payments, the amount received, the refunds and the net of the period (four rows, unpaged) and the totals.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Fourteen.
        /// Response Details: A StorePaymentSummaryResult.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The rows and the totals.</returns>
        Task<StorePaymentSummaryResult> GetPaymentsAsync(StoreSalesPeriodQueryDTO query);

        #endregion GET Methods
    }
}
