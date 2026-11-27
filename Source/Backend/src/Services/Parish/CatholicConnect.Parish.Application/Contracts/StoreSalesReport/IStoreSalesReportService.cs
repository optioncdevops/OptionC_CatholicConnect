namespace CatholicConnect.Parish.Application.Contracts.StoreSalesReport
{
    /// <summary>
    /// Business-logic contract of the financial reports of the Virtual Store (feature 122) for the Parish microservice: the daily sales, the item sales and the payment summary
    /// with their Excel exports. Every method answers a ResultArgs with an explicit StatusCode and StatusMessage; the parish and the user are the token's (UserContextData).
    /// </summary>
    public interface IStoreSalesReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the daily sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Sales report.
        /// Request Flow: StoreSalesReportController.GetDailySales() -> IStoreSalesReportService.GetDailySalesAsync() -> IStoreSalesReportRepository.GetDailyAsync().
        /// Validation Details: StoreDailySalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetDailyAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, sort values and the period.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetDailySalesAsync(StoreDailySalesQueryDTO query);

        /// <summary>
        /// Returns the item sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Sales report.
        /// Request Flow: StoreSalesReportController.GetItemSales() -> IStoreSalesReportService.GetItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync().
        /// Validation Details: StoreItemSalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetItemsAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the period and the category.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetItemSalesAsync(StoreItemSalesQueryDTO query);

        /// <summary>
        /// Returns the payment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Summary report.
        /// Request Flow: StoreSalesReportController.GetPaymentSummary() -> IStoreSalesReportService.GetPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetPaymentsAsync().
        /// Response Details: Success with the rows and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the summary.</returns>
        Task<ResultArgs> GetPaymentSummaryAsync(StoreSalesPeriodQueryDTO query);

        /// <summary>
        /// Returns the daily sales report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Daily Sales report.
        /// Request Flow: StoreSalesReportController.ExportDailySales() -> IStoreSalesReportService.ExportDailySalesAsync() -> IStoreSalesReportRepository.GetDailyAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreDailySalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax days (the paging of the request is ignored); more are refused; a totals row closes the sheet.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetDailyAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The sort values and the period.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportDailySalesAsync(StoreDailySalesQueryDTO query);

        /// <summary>
        /// Returns the item sales report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Item Sales report.
        /// Request Flow: StoreSalesReportController.ExportItemSales() -> IStoreSalesReportService.ExportItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreItemSalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax items (the paging of the request is ignored); more are refused.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetItemsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values, the period and the category.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportItemSalesAsync(StoreItemSalesQueryDTO query);

        /// <summary>
        /// Returns the payment summary as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Summary report.
        /// Request Flow: StoreSalesReportController.ExportPaymentSummary() -> IStoreSalesReportService.ExportPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One row for each payment method and a totals row.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetPaymentsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportPaymentSummaryAsync(StoreSalesPeriodQueryDTO query);

        #endregion GET Methods
    }
}
