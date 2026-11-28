namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreReturn
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreReturnRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreSale_Manage (ActionIds 7, 8 and 9) through IDapperHandler with the parish and the user of UserContextData (the procedure scopes every row to the
    ///   parish); only Result DTOs leave this layer.
    /// </summary>
    public class StoreReturnRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreReturnRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the returns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Returns tab and its export.
        /// Request Flow: IStoreReturnService.GetReturnsAsync() -> IStoreReturnRepository.GetReturnsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The returns of the parish filtered, searched, sorted and paged in SQL; the page, the count and the totals come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync (the page, then the count with the total refunded).
        /// Response Details: A StoreReturnListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and the totals.</returns>
        public async Task<StoreReturnListResult> GetReturnsAsync(StoreReturnQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            parameters.Add(Params.StoreSale.SaleId, query.SaleId, DbType.Int64);
            StoreInventoryRepository.AddPaging(parameters, query);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid =>
            {
                var rows = await grid.ReadAsync<StoreReturnRowResult>();
                var totals = await grid.ReadSingleAsync<StoreReturnTotalsResult>();
                return new StoreReturnListResult { Page = new PagedResult<StoreReturnRowResult> { Items = [.. rows], TotalCount = totals.TotalCount, PageNumber = query.PageNumber, PageSize = query.PageSize }, Totals = totals };
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads one return with its lines.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a return.
        /// Request Flow: IStoreReturnService.GetReturnAsync() -> IStoreReturnRepository.GetReturnAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The return of the parish with its lines.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync (the header, the lines).
        /// Response Details: The detail, or null when the parish has no such return.
        /// </remarks>
        /// <param name="input">The return.</param>
        /// <returns>The return, or null.</returns>
        public async Task<StoreReturnDetailResult?> GetReturnAsync(StoreReturnIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.StoreSale.ReturnId, input.ReturnId, DbType.Int64);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreReturnHeaderResult>();
                return header is null ? null : new StoreReturnDetailResult { Header = header, Lines = [.. await grid.ReadAsync<StoreReturnLineResult>()] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a return and its refund.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Return form.
        /// Request Flow: IStoreReturnService.SaveReturnAsync() -> IStoreReturnRepository.SaveReturnAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the approver); the procedure checks the return period and the returnable quantities, records the refund and posts the Return movements of the restocked lines in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the return, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The sale, reason, refund method, lines, notes and key.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreReturnOutcomeResult> SaveReturnAsync(StoreReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var lines = ToLineTable(input.Lines);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreSale.SaleId, input.SaleId, DbType.Int64);
            parameters.Add(Params.StoreSale.Reason, input.Reason, DbType.String, size: StoreLimits.ReturnReasonMaxLength);
            parameters.Add(Params.StoreSale.RefundMethod, input.RefundMethod, DbType.Byte);
            parameters.Add(Params.StoreSale.Notes, input.Notes, DbType.String, size: StoreLimits.SaleNotesMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreSale.ReturnLines, lines.AsTableValuedParameter(StoredProcedure.StoreReturnLineType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreReturnOutcomeResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the table-valued parameter of the lines of a return (Parish.StoreReturnLineType; each sale line once, the last row of a line wins).
        /// </summary>
        /// <param name="lines">The lines.</param>
        /// <returns>The table to pass as StoredProcedure.StoreReturnLineType.</returns>
        public static DataTable ToLineTable(IEnumerable<StoreReturnLineDTO> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreReturnLineDTO.SaleLineId), typeof(long));
            table.Columns.Add(nameof(StoreReturnLineDTO.Quantity), typeof(int));
            table.Columns.Add(nameof(StoreReturnLineDTO.Restock), typeof(bool));
            foreach (var line in lines.GroupBy(line => line.SaleLineId).Select(group => group.Last()))
            {
                table.Rows.Add(line.SaleLineId, line.Quantity, line.Restock);
            }

            return table;
        }

        #endregion Helpers
    }
}
