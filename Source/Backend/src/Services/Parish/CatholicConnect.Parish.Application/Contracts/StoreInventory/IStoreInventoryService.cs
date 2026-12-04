namespace CatholicConnect.Parish.Application.Contracts.StoreInventory
{
    /// <summary>
    /// Business-logic contract of the stock ledger of the Virtual Store (feature 119) for the Parish microservice. Every method answers a ResultArgs with an explicit
    /// StatusCode and StatusMessage; the parish and the user are the token's (UserContextData).
    /// </summary>
    public interface IStoreInventoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock Balance tab.
        /// Request Flow: StoreInventoryController.GetStockBalance() -> IStoreInventoryService.GetStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStockBalanceAsync(StoreStockBalanceQueryDTO query);

        /// <summary>
        /// Returns the three cards of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Total Items, Low Stock and Out Of Stock cards.
        /// Request Flow: StoreInventoryController.GetStockSummary() -> IStoreInventoryService.GetStockSummaryAsync() -> IStoreInventoryRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetSummaryAsync().
        /// Response Details: Success with the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        Task<ResultArgs> GetStockSummaryAsync();

        /// <summary>
        /// Returns one page of the stock history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock History tab.
        /// Request Flow: StoreInventoryController.GetStockMovements() -> IStoreInventoryService.GetStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStockMovementsAsync(StoreStockMovementQueryDTO query);

        /// <summary>
        /// Returns the movement report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The Movement Report tab.
        /// Request Flow: StoreInventoryController.GetMovementReport() -> IStoreInventoryService.GetMovementReportAsync() -> IStoreInventoryRepository.GetMovementReportAsync().
        /// Validation Details: StoreMovementReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementReportAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the filters and the period.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetMovementReportAsync(StoreMovementReportQueryDTO query);

        /// <summary>
        /// Returns one page of the low stock list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Low Stock tab.
        /// Request Flow: StoreInventoryController.GetLowStock() -> IStoreInventoryService.GetLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetLowStockAsync(StoreLowStockQueryDTO query);

        /// <summary>
        /// Returns the item options of the stock forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item select of the Stock In, Stock Out and Adjustment forms.
        /// Request Flow: StoreInventoryController.GetStockItemOptions() -> IStoreInventoryService.GetStockItemOptionsAsync() -> IStoreInventoryRepository.GetItemOptionsAsync().
        /// Validation Details: StoreStockItemOptionsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetItemOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the category and the item of the open form.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetStockItemOptionsAsync(StoreStockItemOptionsQueryDTO query);

        /// <summary>
        /// Returns the stock balance ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock Balance tab.
        /// Request Flow: StoreInventoryController.PrintStockBalance() -> IStoreInventoryService.PrintStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows; more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintStockBalanceAsync(StoreStockBalanceQueryDTO query);

        /// <summary>
        /// Returns the stock balance as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock Balance tab.
        /// Request Flow: StoreInventoryController.ExportStockBalance() -> IStoreInventoryService.ExportStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportStockBalanceAsync(StoreStockBalanceQueryDTO query);

        /// <summary>
        /// Returns the stock history ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock History tab.
        /// Request Flow: StoreInventoryController.PrintStockMovements() -> IStoreInventoryService.PrintStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows; more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintStockMovementsAsync(StoreStockMovementQueryDTO query);

        /// <summary>
        /// Returns the stock history as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock History tab.
        /// Request Flow: StoreInventoryController.ExportStockMovements() -> IStoreInventoryService.ExportStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportStockMovementsAsync(StoreStockMovementQueryDTO query);

        /// <summary>
        /// Returns the low stock list ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Low Stock tab.
        /// Request Flow: StoreInventoryController.PrintLowStock() -> IStoreInventoryService.PrintLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows; more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintLowStockAsync(StoreLowStockQueryDTO query);

        /// <summary>
        /// Returns the low stock list as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Low Stock tab.
        /// Request Flow: StoreInventoryController.ExportLowStock() -> IStoreInventoryService.ExportLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportLowStockAsync(StoreLowStockQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Posts a Stock In.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In form.
        /// Request Flow: StoreInventoryController.SaveStockIn() -> IStoreInventoryService.SaveStockInAsync() -> IStoreInventoryRepository.StockInAsync().
        /// Validation Details: StoreStockInDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the item, the quantity, the source and the day; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.StockInAsync().
        /// Response Details: Created with "Stock Added Successfully." and the movement; UnAuthorized; NotFound; Conflict (the item is archived); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, quantity, source, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveStockInAsync(StoreStockInDTO input);

        /// <summary>
        /// Posts the Stock In of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In grid.
        /// Request Flow: StoreInventoryController.SaveBulkStockIn() -> IStoreInventoryService.SaveBulkStockInAsync() -> IStoreInventoryRepository.StockInBulkAsync().
        /// Validation Details: StoreBulkStockInDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One Stock In movement for each item, all or none; answers how many items were stocked in.
        /// Repository Interaction: Calls IStoreInventoryRepository.StockInBulkAsync().
        /// Response Details: Created with "{n} Items Stocked In Successfully."; UnAuthorized; Conflict (an item is archived); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows, source, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveBulkStockInAsync(StoreBulkStockInDTO input);

        /// <summary>
        /// Posts a Stock Out.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock Out form.
        /// Request Flow: StoreInventoryController.SaveStockOut() -> IStoreInventoryService.SaveStockOutAsync() -> IStoreInventoryRepository.StockOutAsync().
        /// Validation Details: StoreStockOutDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses a quantity above the physical stock; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.StockOutAsync().
        /// Response Details: Created with "Stock Removed Successfully." and the movement; UnAuthorized; NotFound; Conflict (the item is archived); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, quantity, reason code, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveStockOutAsync(StoreStockOutDTO input);

        /// <summary>
        /// Posts an Adjustment.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Adjustment form (a counted quantity).
        /// Request Flow: StoreInventoryController.SaveAdjustment() -> IStoreInventoryService.SaveAdjustmentAsync() -> IStoreInventoryRepository.AdjustAsync().
        /// Validation Details: StoreAdjustmentDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure records the difference and requires a reason; a counted quantity equal to the current one posts nothing; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.AdjustAsync().
        /// Response Details: Created with "Stock Adjusted Successfully." (Success with "The Quantity Is Already Correct." when nothing changed); UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, counted quantity, reason, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAdjustmentAsync(StoreAdjustmentDTO input);

        /// <summary>
        /// Posts the adjustments of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the bulk adjustment grid.
        /// Request Flow: StoreInventoryController.SaveBulkAdjustment() -> IStoreInventoryService.SaveBulkAdjustmentAsync() -> IStoreInventoryRepository.AdjustBulkAsync().
        /// Validation Details: StoreBulkAdjustmentDTOValidator ran before the action (one to 200 different items, each count 0 to 99,999, a reason for every row or for the batch); the request must carry a user.
        /// Business Logic: One Adjustment movement for each changed item; answers how many changed: "{n} Items Adjusted Successfully."; none changed is refused.
        /// Repository Interaction: Calls IStoreInventoryRepository.AdjustBulkAsync().
        /// Response Details: Success with the message; UnAuthorized; UnprocessableEntity (nothing changed, a reason is missing or a count is out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows, the reason of the batch, the day and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveBulkAdjustmentAsync(StoreBulkAdjustmentDTO input);

        /// <summary>
        /// Reverses a movement.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reverse action of the stock history.
        /// Request Flow: StoreInventoryController.ReverseMovement() -> IStoreInventoryService.ReverseMovementAsync() -> IStoreInventoryRepository.ReverseAsync().
        /// Validation Details: StoreReversalDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A movement that is a reversal or was already reversed is refused; a reversal that would leave less than 0 is refused; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.ReverseAsync().
        /// Response Details: Created with "Movement Reversed Successfully." and the movement; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The movement, reason and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReverseMovementAsync(StoreReversalDTO input);

        #endregion POST Methods
    }
}
