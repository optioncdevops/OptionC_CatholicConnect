namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreInventory
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreInventoryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreInventory_Manage through IDapperHandler with the parish and the user of UserContextData on every action (the procedure scopes every row to
    ///   the parish, locks the item row and posts the movement); only Result DTOs leave this layer.
    /// </summary>
    public class StoreInventoryRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreInventoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Stock Balance tab, its print and its export.
        /// Request Flow: IStoreInventoryService.GetStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live items that are not archived, filtered by category and availability, searched, sorted and paged in SQL; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreInventoryManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreStockBalanceResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreStockBalanceResult>> GetBalanceAsync(StoreStockBalanceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.AvailabilityId, query.AvailabilityId, DbType.Byte);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreInventoryManage, parameters, async grid => new PagedResult<StoreStockBalanceResult>
            {
                Items = [.. await grid.ReadAsync<StoreStockBalanceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<StoreStockSummaryResult> GetSummaryAsync()
        {
            var summary = await dapperHandler.QuerySingleAsync<StoreStockSummaryResult>(StoredProcedure.StoreInventoryManage, Scope(DefaultNumber.Seven), CommandType.StoredProcedure);
            return summary;
        }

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
        public async Task<PagedResult<StoreStockMovementResult>> GetMovementsAsync(StoreStockMovementQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StoreInventory.ItemId, query.ItemId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.StoreInventory.MovementType, query.MovementType, DbType.Byte);
            parameters.Add(Params.StoreInventory.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreInventory.DateTo, query.DateTo, DbType.Date);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreInventoryManage, parameters, async grid => new PagedResult<StoreStockMovementResult>
            {
                Items = [.. await grid.ReadAsync<StoreStockMovementResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<StoreMovementReportResult> GetMovementReportAsync(StoreMovementReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.StoreInventory.ItemId, query.ItemId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.StoreInventory.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreInventory.DateTo, query.DateTo, DbType.Date);
            AddPaging(parameters, query);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreInventoryManage, parameters, async grid => new StoreMovementReportResult
            {
                Page = new PagedResult<StoreMovementReportRowResult>
                {
                    Items = [.. await grid.ReadAsync<StoreMovementReportRowResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                },
                Totals = await grid.ReadSingleAsync<StoreMovementReportTotalsResult>()
            }, CommandType.StoredProcedure);
            return report;
        }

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
        public async Task<PagedResult<StoreStockBalanceResult>> GetLowStockAsync(StoreLowStockQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreInventoryManage, parameters, async grid => new PagedResult<StoreStockBalanceResult>
            {
                Items = [.. await grid.ReadAsync<StoreStockBalanceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<List<StoreStockItemOptionResult>> GetItemOptionsAsync(StoreStockItemOptionsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eleven);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.StoreInventory.ItemId, query.ItemId, DbType.Int32);
            var options = await dapperHandler.QueryAsync<StoreStockItemOptionResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return [.. options];
        }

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
        public async Task<StoreStockPostResult> StockInAsync(StoreStockInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddPostParameters(parameters, input);
            parameters.Add(Params.StoreInventory.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.StoreInventory.SourceType, input.SourceType, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        public async Task<StoreStockPostResult> StockOutAsync(StoreStockOutDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            AddPostParameters(parameters, input);
            parameters.Add(Params.StoreInventory.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.StoreInventory.ReasonCode, input.ReasonCode, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        public async Task<StoreStockPostResult> AdjustAsync(StoreAdjustmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            AddPostParameters(parameters, input);
            parameters.Add(Params.StoreInventory.CountedQuantity, input.CountedQuantity, DbType.Int32);
            parameters.Add(Params.StoreInventory.Reason, input.Reason, DbType.String, size: StoreLimits.StockReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        public async Task<StoreStockPostResult> ReverseAsync(StoreReversalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.StoreInventory.LinkedMovementId, input.MovementId, DbType.Int64);
            parameters.Add(Params.StoreInventory.Reason, input.Reason, DbType.String, size: StoreLimits.StockReasonMaxLength);
            parameters.Add(Params.StoreInventory.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        public async Task<StoreStockPostResult> StockInBulkAsync(StoreBulkStockInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = ToStockInTable(input.Rows);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StoreInventory.SourceType, input.SourceType, DbType.Byte);
            parameters.Add(Params.StoreInventory.Reference, input.Reference, DbType.String, size: StoreLimits.StockReferenceMaxLength);
            parameters.Add(Params.StoreInventory.Notes, input.Notes, DbType.String, size: StoreLimits.StockNotesMaxLength);
            parameters.Add(Params.StoreInventory.MovementDate, input.MovementDate, DbType.Date);
            parameters.Add(Params.StoreInventory.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreInventory.Rows, rows.AsTableValuedParameter(StoredProcedure.StoreStockInType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryStockInBulk, parameters, CommandType.StoredProcedure);
            return outcome;
        }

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
        public async Task<StoreStockPostResult> AdjustBulkAsync(StoreBulkAdjustmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = ToAdjustmentTable(input.Rows);
            var parameters = Scope(DefaultNumber.Ten);
            parameters.Add(Params.StoreInventory.Reason, input.Reason, DbType.String, size: StoreLimits.StockReasonMaxLength);
            parameters.Add(Params.StoreInventory.MovementDate, input.MovementDate, DbType.Date);
            parameters.Add(Params.StoreInventory.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreInventory.Adjustments, rows.AsTableValuedParameter(StoredProcedure.StoreAdjustmentType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreStockPostResult>(StoredProcedure.StoreInventoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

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

        /// <summary>
        /// Adds the shared paging, search and sort values of a list query.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Adds the columns every single posting shares: the item, the day, the reference, the notes and the key of the submission.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The posting.</param>
        public static void AddPostParameters(DynamicParameters parameters, StoreStockBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.StoreInventory.ItemId, input.ItemId, DbType.Int32);
            parameters.Add(Params.StoreInventory.MovementDate, input.MovementDate, DbType.Date);
            parameters.Add(Params.StoreInventory.Reference, input.Reference, DbType.String, size: StoreLimits.StockReferenceMaxLength);
            parameters.Add(Params.StoreInventory.Notes, input.Notes, DbType.String, size: StoreLimits.StockNotesMaxLength);
            parameters.Add(Params.StoreInventory.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
        }

        /// <summary>
        /// Builds the table-valued parameter of the Stock In grid (Parish.StoreStockInType; each item once, the last row of an item wins).
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The table to pass as StoredProcedure.StoreStockInType.</returns>
        public static DataTable ToStockInTable(IEnumerable<StoreStockInRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreStockInRowDTO.ItemId), typeof(int));
            table.Columns.Add(nameof(StoreStockInRowDTO.Quantity), typeof(int));
            foreach (var row in rows.GroupBy(row => row.ItemId).Select(group => group.Last()))
            {
                table.Rows.Add(row.ItemId, row.Quantity);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of a bulk adjustment (Parish.StoreAdjustmentType; each item once, the last row of an item wins).
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The table to pass as StoredProcedure.StoreAdjustmentType.</returns>
        public static DataTable ToAdjustmentTable(IEnumerable<StoreAdjustmentRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreAdjustmentRowDTO.ItemId), typeof(int));
            table.Columns.Add(nameof(StoreAdjustmentRowDTO.CountedQuantity), typeof(int));
            table.Columns.Add(nameof(StoreAdjustmentRowDTO.Reason), typeof(string));
            foreach (var row in rows.GroupBy(row => row.ItemId).Select(group => group.Last()))
            {
                table.Rows.Add(row.ItemId, row.CountedQuantity, row.Reason);
            }

            return table;
        }

        #endregion Helpers
    }
}
