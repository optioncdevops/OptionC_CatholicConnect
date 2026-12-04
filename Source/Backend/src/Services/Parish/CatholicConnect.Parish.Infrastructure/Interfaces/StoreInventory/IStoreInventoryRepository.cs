namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreInventory
{
    /// <summary>
    /// Data-access contract of the stock ledger of the Virtual Store (feature 119) for the Parish microservice: the stock balance, the history, the movement report, the
    /// low stock list, the item options and the postings (Stock In, Stock Out, Adjustment, bulk adjustment, Reversal). The parish and the user are the token's
    /// (UserContextData); every row is scoped to the parish by the procedure.
    /// </summary>
    public interface IStoreInventoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Stock Balance tab, its print and its export.
        /// Request Flow: IStoreInventoryService.GetStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live items that are not archived, filtered by category and availability, searched, sorted and paged in SQL.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreStockBalanceResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreStockBalanceResult>> GetBalanceAsync(StoreStockBalanceQueryDTO query);

        /// <summary>
        /// Reads the three cards of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Total Items, Low Stock and Out Of Stock cards.
        /// Request Flow: IStoreInventoryService.GetStockSummaryAsync() -> IStoreInventoryRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counts the live items that are not archived.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The three counts.
        /// </remarks>
        /// <returns>The summary.</returns>
        Task<StoreStockSummaryResult> GetSummaryAsync();

        /// <summary>
        /// Reads one page of the stock history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Stock History tab, its print and its export.
        /// Request Flow: IStoreInventoryService.GetStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The movements of the parish filtered by item, category, type and day range, searched, sorted (newest first by default) and paged in SQL.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreStockMovementResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreStockMovementResult>> GetMovementsAsync(StoreStockMovementQueryDTO query);

        /// <summary>
        /// Reads the movement report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Movement Report tab.
        /// Request Flow: IStoreInventoryService.GetMovementReportAsync() -> IStoreInventoryRepository.GetMovementReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Per item the opening balance, receipts, issues, adjustments, reversals and the closing balance of the parish-local day range (this month up to today by default), and the totals.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync (the page, the count, the totals).
        /// Response Details: A StoreMovementReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the filters and the period.</param>
        /// <returns>The page, the total count and the totals.</returns>
        Task<StoreMovementReportResult> GetMovementReportAsync(StoreMovementReportQueryDTO query);

        /// <summary>
        /// Reads one page of the low stock list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Low Stock tab, its print and its export.
        /// Request Flow: IStoreInventoryService.GetLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The items at or below their low stock level (the item's, else the store's default), the out of stock items included.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreStockBalanceResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreStockBalanceResult>> GetLowStockAsync(StoreLowStockQueryDTO query);

        /// <summary>
        /// Reads the item options of the stock forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item select of the Stock In, Stock Out and Adjustment forms.
        /// Request Flow: IStoreInventoryService.GetStockItemOptionsAsync() -> IStoreInventoryRepository.GetItemOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 50 live items that are not archived, matching the search; the item of an open form is always among them (a short list, unpaged).
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Eleven through IDapperHandler.QueryAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <param name="query">The search, the category and the item of the open form.</param>
        /// <returns>The options.</returns>
        Task<List<StoreStockItemOptionResult>> GetItemOptionsAsync(StoreStockItemOptionsQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Posts a Stock In.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In form.
        /// Request Flow: IStoreInventoryService.SaveStockInAsync() -> IStoreInventoryRepository.StockInAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure locks the item, checks the rules and posts one movement; a repeated key answers the first movement.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the movement, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item, quantity, source, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> StockInAsync(StoreStockInDTO input);

        /// <summary>
        /// Posts the Stock In of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In grid.
        /// Request Flow: IStoreInventoryService.SaveBulkStockInAsync() -> IStoreInventoryRepository.StockInBulkAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId and the rows as Parish.StoreStockInType; the procedure posts one Stock In for each item or none.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryStockInBulk through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of items stocked in, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The rows, source, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> StockInBulkAsync(StoreBulkStockInDTO input);

        /// <summary>
        /// Posts a Stock Out.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock Out form.
        /// Request Flow: IStoreInventoryService.SaveStockOutAsync() -> IStoreInventoryRepository.StockOutAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure refuses a quantity above the physical stock (-14).
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the movement, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item, quantity, reason code, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> StockOutAsync(StoreStockOutDTO input);

        /// <summary>
        /// Posts an Adjustment.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Adjustment form (a counted quantity).
        /// Request Flow: IStoreInventoryService.SaveAdjustmentAsync() -> IStoreInventoryRepository.AdjustAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure records the difference between the counted and the current quantity and requires a reason (-13).
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 (and the movement when the quantity changed), or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item, counted quantity, reason, day, reference, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> AdjustAsync(StoreAdjustmentDTO input);

        /// <summary>
        /// Reverses a movement.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reverse action of the stock history.
        /// Request Flow: IStoreInventoryService.ReverseMovementAsync() -> IStoreInventoryRepository.ReverseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure posts a linked Reversal of a movement that is not a reversal and not yet reversed, and refuses a reversal that would leave less than 0.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the reversal movement, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The movement, reason and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> ReverseAsync(StoreReversalDTO input);

        /// <summary>
        /// Posts the adjustments of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the bulk adjustment grid.
        /// Request Flow: IStoreInventoryService.SaveBulkAdjustmentAsync() -> IStoreInventoryRepository.AdjustBulkAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId and the rows as Parish.StoreAdjustmentType; the procedure posts one Adjustment for each changed item.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Ten through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of items changed, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The rows, the reason of the batch, the day and the key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreStockPostResult> AdjustBulkAsync(StoreBulkAdjustmentDTO input);

        #endregion POST Methods
    }
}
