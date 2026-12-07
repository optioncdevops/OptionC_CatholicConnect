namespace CatholicConnect.Parish.API.Controllers.StoreInventory
{
    /// <summary>
    /// API controller for the stock ledger of the Virtual Store of the Parish microservice (menu Administration > Virtual Store, Inventory tab, feature 119): the stock
    /// balance, the history, the movement report and the low stock list with their print and export, and the postings Stock In, Stock Out, Adjustment, bulk adjustment and
    /// Reversal. Every action needs a signed-in user with the right on the feature (Read for the lists, Read/Write for a posting); the parish and the user are the token's.
    /// A posted movement is never changed or deleted: a correction is a linked reversal.
    /// Service Responsibility:
    /// - IStoreInventoryService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreInventory)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreInventory.ControllerDescription)]
    public class StoreInventoryController(IStoreInventoryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock Balance tab (server-side paging, search, sort and the category and availability filters).
        /// Request Flow: Client API GET -> StoreInventoryController.GetStockBalance() -> IStoreInventoryService.GetStockBalanceAsync() -> Database.
        /// Validation Details: StoreStockBalanceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetStockBalanceAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreStockBalanceResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStockBalance)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetStockBalanceSummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetStockBalanceDescription)]
        public async Task<IActionResult> GetStockBalance([FromQuery] StoreStockBalanceQueryDTO query)
        {
            return ApiResultArgs(await service.GetStockBalanceAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the three cards of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Total Items, Low Stock and Out Of Stock cards.
        /// Request Flow: Client API GET -> StoreInventoryController.GetStockSummary() -> IStoreInventoryService.GetStockSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetStockSummaryAsync().
        /// Response Details: Standard ResultArgs holding a StoreStockSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The three counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStockSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetStockSummarySummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetStockSummaryDescription)]
        public async Task<IActionResult> GetStockSummary()
        {
            return ApiResultArgs(await service.GetStockSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the stock history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock History tab (server-side paging, search, sort, the item, category, type and day filters).
        /// Request Flow: Client API GET -> StoreInventoryController.GetStockMovements() -> IStoreInventoryService.GetStockMovementsAsync() -> Database.
        /// Validation Details: StoreStockMovementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetStockMovementsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreStockMovementResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStockMovements)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetStockMovementsSummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetStockMovementsDescription)]
        public async Task<IActionResult> GetStockMovements([FromQuery] StoreStockMovementQueryDTO query)
        {
            return ApiResultArgs(await service.GetStockMovementsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the movement report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The Movement Report tab (per item: opening balance, receipts, issues, adjustments, reversals, closing balance, and the totals).
        /// Request Flow: Client API GET -> StoreInventoryController.GetMovementReport() -> IStoreInventoryService.GetMovementReportAsync() -> Database.
        /// Validation Details: StoreMovementReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetMovementReportAsync().
        /// Response Details: Standard ResultArgs holding a StoreMovementReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the filters and the period.</param>
        /// <returns>The page, the total count and the totals.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMovementReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetMovementReportSummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetMovementReportDescription)]
        public async Task<IActionResult> GetMovementReport([FromQuery] StoreMovementReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetMovementReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the low stock list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Low Stock tab (the items at or below their low stock level, the out of stock items included).
        /// Request Flow: Client API GET -> StoreInventoryController.GetLowStock() -> IStoreInventoryService.GetLowStockAsync() -> Database.
        /// Validation Details: StoreLowStockQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetLowStockAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreStockBalanceResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLowStock)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetLowStockSummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetLowStockDescription)]
        public async Task<IActionResult> GetLowStock([FromQuery] StoreLowStockQueryDTO query)
        {
            return ApiResultArgs(await service.GetLowStockAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the item options of the stock forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item select of the Stock In, Stock Out and Adjustment forms (at most 50 items, searchable).
        /// Request Flow: Client API GET -> StoreInventoryController.GetStockItemOptions() -> IStoreInventoryService.GetStockItemOptionsAsync() -> Database.
        /// Validation Details: StoreStockItemOptionsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.GetStockItemOptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of StoreStockItemOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search, the category and the item of the open form.</param>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStockItemOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.GetStockItemOptionsSummary, Description = ParishSwaggerOperationDocs.StoreInventory.GetStockItemOptionsDescription)]
        public async Task<IActionResult> GetStockItemOptions([FromQuery] StoreStockItemOptionsQueryDTO query)
        {
            return ApiResultArgs(await service.GetStockItemOptionsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the stock balance that matches the filters, ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock Balance tab.
        /// Request Flow: Client API GET -> StoreInventoryController.PrintStockBalance() -> IStoreInventoryService.PrintStockBalanceAsync() -> Database.
        /// Validation Details: StoreStockBalanceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.PrintStockBalanceAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult of StoreStockBalanceResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The print data.</returns>
        /// <response code="200">The print data.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be printed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintStockBalance)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.PrintStockBalanceSummary, Description = ParishSwaggerOperationDocs.StoreInventory.PrintStockBalanceDescription)]
        public async Task<IActionResult> PrintStockBalance([FromQuery] StoreStockBalanceQueryDTO query)
        {
            return ApiResultArgs(await service.PrintStockBalanceAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the stock balance that matches the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock Balance tab.
        /// Request Flow: Client API GET -> StoreInventoryController.ExportStockBalance() -> IStoreInventoryService.ExportStockBalanceAsync() -> Database.
        /// Validation Details: StoreStockBalanceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.ExportStockBalanceAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportStockBalance)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.ExportStockBalanceSummary, Description = ParishSwaggerOperationDocs.StoreInventory.ExportStockBalanceDescription)]
        public async Task<IActionResult> ExportStockBalance([FromQuery] StoreStockBalanceQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportStockBalanceAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the stock history that matches the filters, ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock History tab.
        /// Request Flow: Client API GET -> StoreInventoryController.PrintStockMovements() -> IStoreInventoryService.PrintStockMovementsAsync() -> Database.
        /// Validation Details: StoreStockMovementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.PrintStockMovementsAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult of StoreStockMovementResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The print data.</returns>
        /// <response code="200">The print data.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be printed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintStockMovements)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.PrintStockMovementsSummary, Description = ParishSwaggerOperationDocs.StoreInventory.PrintStockMovementsDescription)]
        public async Task<IActionResult> PrintStockMovements([FromQuery] StoreStockMovementQueryDTO query)
        {
            return ApiResultArgs(await service.PrintStockMovementsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the stock history that matches the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock History tab.
        /// Request Flow: Client API GET -> StoreInventoryController.ExportStockMovements() -> IStoreInventoryService.ExportStockMovementsAsync() -> Database.
        /// Validation Details: StoreStockMovementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.ExportStockMovementsAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportStockMovements)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.ExportStockMovementsSummary, Description = ParishSwaggerOperationDocs.StoreInventory.ExportStockMovementsDescription)]
        public async Task<IActionResult> ExportStockMovements([FromQuery] StoreStockMovementQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportStockMovementsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the low stock list, ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Low Stock tab.
        /// Request Flow: Client API GET -> StoreInventoryController.PrintLowStock() -> IStoreInventoryService.PrintLowStockAsync() -> Database.
        /// Validation Details: StoreLowStockQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.PrintLowStockAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult of StoreStockBalanceResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>The print data.</returns>
        /// <response code="200">The print data.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be printed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintLowStock)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.PrintLowStockSummary, Description = ParishSwaggerOperationDocs.StoreInventory.PrintLowStockDescription)]
        public async Task<IActionResult> PrintLowStock([FromQuery] StoreLowStockQueryDTO query)
        {
            return ApiResultArgs(await service.PrintLowStockAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the low stock list to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Low Stock tab.
        /// Request Flow: Client API GET -> StoreInventoryController.ExportLowStock() -> IStoreInventoryService.ExportLowStockAsync() -> Database.
        /// Validation Details: StoreLowStockQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.ExportLowStockAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">More rows match than can be exported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportLowStock)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.ExportLowStockSummary, Description = ParishSwaggerOperationDocs.StoreInventory.ExportLowStockDescription)]
        public async Task<IActionResult> ExportLowStock([FromQuery] StoreLowStockQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportLowStockAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Posts a Stock In of one item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In form (a purchase or a donation).
        /// Request Flow: Client API POST -> StoreInventoryController.SaveStockIn() -> IStoreInventoryService.SaveStockInAsync() -> Database.
        /// Validation Details: StoreStockInDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.SaveStockInAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The item, quantity, source, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Posted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The item is not an item of the parish.</response>
        /// <response code="409">The item is archived.</response>
        /// <response code="422">The source, the quantity or the day is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStockIn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.SaveStockInSummary, Description = ParishSwaggerOperationDocs.StoreInventory.SaveStockInDescription)]
        public async Task<IActionResult> SaveStockIn([FromBody] StoreStockInDTO input)
        {
            return ApiResultArgs(await service.SaveStockInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Posts a Stock Out of one item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock Out form (damage, loss, internal use or free distribution).
        /// Request Flow: Client API POST -> StoreInventoryController.SaveStockOut() -> IStoreInventoryService.SaveStockOutAsync() -> Database.
        /// Validation Details: StoreStockOutDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.SaveStockOutAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The item, quantity, reason code, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Posted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The item is not an item of the parish.</response>
        /// <response code="409">The item is archived.</response>
        /// <response code="422">The quantity is above the physical stock, or the reason or the day is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStockOut)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.SaveStockOutSummary, Description = ParishSwaggerOperationDocs.StoreInventory.SaveStockOutDescription)]
        public async Task<IActionResult> SaveStockOut([FromBody] StoreStockOutDTO input)
        {
            return ApiResultArgs(await service.SaveStockOutAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Posts an Adjustment to the counted quantity of one item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Adjustment form (a counted quantity and a reason; the difference is recorded).
        /// Request Flow: Client API POST -> StoreInventoryController.SaveAdjustment() -> IStoreInventoryService.SaveAdjustmentAsync() -> Database.
        /// Validation Details: StoreAdjustmentDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.SaveAdjustmentAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 201 (200 when the quantity was already correct), or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The item, counted quantity, reason, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Posted.</response>
        /// <response code="200">The quantity was already correct: nothing was posted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The item is not an item of the parish.</response>
        /// <response code="409">The item is archived.</response>
        /// <response code="422">The counted quantity or the day is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveAdjustment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.SaveAdjustmentSummary, Description = ParishSwaggerOperationDocs.StoreInventory.SaveAdjustmentDescription)]
        public async Task<IActionResult> SaveAdjustment([FromBody] StoreAdjustmentDTO input)
        {
            return ApiResultArgs(await service.SaveAdjustmentAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Posts a Stock In of many items at once.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In grid (one Stock In movement for each item, all or none).
        /// Request Flow: Client API POST -> StoreInventoryController.SaveBulkStockIn() -> IStoreInventoryService.SaveBulkStockInAsync() -> Database.
        /// Validation Details: StoreBulkStockInDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.SaveBulkStockInAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The rows, source, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The number of items stocked in.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">An item is archived.</response>
        /// <response code="422">A quantity, the source or the day is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveBulkStockIn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.SaveBulkStockInSummary, Description = ParishSwaggerOperationDocs.StoreInventory.SaveBulkStockInDescription)]
        public async Task<IActionResult> SaveBulkStockIn([FromBody] StoreBulkStockInDTO input)
        {
            return ApiResultArgs(await service.SaveBulkStockInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Posts the counted quantity of many items at once.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the bulk adjustment grid (one Adjustment movement for each changed item).
        /// Request Flow: Client API POST -> StoreInventoryController.SaveBulkAdjustment() -> IStoreInventoryService.SaveBulkAdjustmentAsync() -> Database.
        /// Validation Details: StoreBulkAdjustmentDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.SaveBulkAdjustmentAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The rows, the reason of the batch, the day and the key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The number of items adjusted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">No item changed, or a reason, a count or the day is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveBulkAdjustment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.SaveBulkAdjustmentSummary, Description = ParishSwaggerOperationDocs.StoreInventory.SaveBulkAdjustmentDescription)]
        public async Task<IActionResult> SaveBulkAdjustment([FromBody] StoreBulkAdjustmentDTO input)
        {
            return ApiResultArgs(await service.SaveBulkAdjustmentAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Posts a linked Reversal of a movement.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reverse action of the stock history (a posted movement is never edited or deleted).
        /// Request Flow: Client API POST -> StoreInventoryController.ReverseMovement() -> IStoreInventoryService.ReverseMovementAsync() -> Database.
        /// Validation Details: StoreReversalDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreInventoryService.ReverseMovementAsync().
        /// Response Details: Standard ResultArgs holding the outcome with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The movement, reason and key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Reversed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The movement is not a movement of the parish.</response>
        /// <response code="409">The movement is a reversal, was already reversed, or its item is archived.</response>
        /// <response code="422">The reversal would leave less than 0.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ReverseMovement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreInventory.ReverseMovementSummary, Description = ParishSwaggerOperationDocs.StoreInventory.ReverseMovementDescription)]
        public async Task<IActionResult> ReverseMovement([FromBody] StoreReversalDTO input)
        {
            return ApiResultArgs(await service.ReverseMovementAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
