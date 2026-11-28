namespace CatholicConnect.Parish.API.Controllers.StoreSalesReport
{
    /// <summary>
    /// API controller for the financial reports of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Reports tab, feature 122, Admin and Pastor by
    /// default): the daily sales, the item sales and the payment summary of a period with their Excel exports. Every action needs a signed-in user with the right on the feature;
    /// the parish is the token's.
    /// Service Responsibility:
    /// - IStoreSalesReportService reads the figures, builds the exports and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreFinancialReports)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreSalesReport.ControllerDescription)]
    public class StoreSalesReportController(IStoreSalesReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the daily sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Sales report (one page of days and the totals of the period).
        /// Request Flow: Client API GET -> StoreSalesReportController.GetDailySales() -> IStoreSalesReportService.GetDailySalesAsync() -> Database.
        /// Validation Details: StoreDailySalesQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.GetDailySalesAsync().
        /// Response Details: Standard ResultArgs holding a StoreDailySalesReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, sort values and the period.</param>
        /// <returns>The page and the totals.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDailySales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.GetDailySalesSummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.GetDailySalesDescription)]
        public async Task<IActionResult> GetDailySales([FromQuery] StoreDailySalesQueryDTO query)
        {
            return ApiResultArgs(await service.GetDailySalesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the item sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Sales report (one page of items and the totals).
        /// Request Flow: Client API GET -> StoreSalesReportController.GetItemSales() -> IStoreSalesReportService.GetItemSalesAsync() -> Database.
        /// Validation Details: StoreItemSalesQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.GetItemSalesAsync().
        /// Response Details: Standard ResultArgs holding a StoreItemSalesReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the period and the category.</param>
        /// <returns>The page and the totals.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetItemSales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.GetItemSalesSummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.GetItemSalesDescription)]
        public async Task<IActionResult> GetItemSales([FromQuery] StoreItemSalesQueryDTO query)
        {
            return ApiResultArgs(await service.GetItemSalesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the payment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Summary report (one row for each payment method and the totals).
        /// Request Flow: Client API GET -> StoreSalesReportController.GetPaymentSummary() -> IStoreSalesReportService.GetPaymentSummaryAsync() -> Database.
        /// Validation Details: StoreSalesPeriodQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.GetPaymentSummaryAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The rows and the totals.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="400">The period is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPaymentSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.GetPaymentSummarySummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.GetPaymentSummaryDescription)]
        public async Task<IActionResult> GetPaymentSummary([FromQuery] StoreSalesPeriodQueryDTO query)
        {
            return ApiResultArgs(await service.GetPaymentSummaryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the daily sales report to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Daily Sales report.
        /// Request Flow: Client API GET -> StoreSalesReportController.ExportDailySales() -> IStoreSalesReportService.ExportDailySalesAsync() -> Database.
        /// Validation Details: StoreDailySalesQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.ExportDailySalesAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The sort values and the period.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportDailySales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.ExportDailySalesSummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.ExportDailySalesDescription)]
        public async Task<IActionResult> ExportDailySales([FromQuery] StoreDailySalesQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportDailySalesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the item sales report to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Item Sales report.
        /// Request Flow: Client API GET -> StoreSalesReportController.ExportItemSales() -> IStoreSalesReportService.ExportItemSalesAsync() -> Database.
        /// Validation Details: StoreItemSalesQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.ExportItemSalesAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values, the period and the category.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportItemSales)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.ExportItemSalesSummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.ExportItemSalesDescription)]
        public async Task<IActionResult> ExportItemSales([FromQuery] StoreItemSalesQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportItemSalesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the payment summary to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Summary report.
        /// Request Flow: Client API GET -> StoreSalesReportController.ExportPaymentSummary() -> IStoreSalesReportService.ExportPaymentSummaryAsync() -> Database.
        /// Validation Details: StoreSalesPeriodQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreSalesReportService.ExportPaymentSummaryAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The period is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportPaymentSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreSalesReport.ExportPaymentSummarySummary, Description = ParishSwaggerOperationDocs.StoreSalesReport.ExportPaymentSummaryDescription)]
        public async Task<IActionResult> ExportPaymentSummary([FromQuery] StoreSalesPeriodQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportPaymentSummaryAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
