namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreSale
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreSaleRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreSale_Manage through IDapperHandler with the parish, the user and the role of UserContextData (the procedure scopes every row to the parish); only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class StoreSaleRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreSaleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the sales history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sales History tab and its export.
        /// Request Flow: IStoreSaleService.GetSalesAsync() -> IStoreSaleRepository.GetSalesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The sales of the parish filtered, searched, sorted and paged in SQL; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreSaleRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreSaleRowResult>> GetSalesAsync(StoreSaleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            parameters.Add(Params.StoreSale.PaymentMethod, query.PaymentMethod, DbType.Byte);
            parameters.Add(Params.StoreSale.SaleStatus, query.SaleStatus, DbType.Byte);
            parameters.Add(Params.StoreSale.MemberId, query.MemberId, DbType.Int32);
            StoreInventoryRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid => new PagedResult<StoreSaleRowResult>
            {
                Items = [.. await grid.ReadAsync<StoreSaleRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one sale with its lines, payments and returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt, its reprint and the return form.
        /// Request Flow: IStoreSaleService.GetSaleAsync() -> IStoreSaleRepository.GetSaleAsync() -> SQL Server.
        /// Validation Details: None; the lookup DTO was validated before the action ran.
        /// Business Logic: The sale of the parish found by identifier or receipt number, with the store details of the receipt.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the header, the lines, the payments, the returns).
        /// Response Details: The detail, or null when the parish has no such sale.
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>The sale, or null.</returns>
        public async Task<StoreSaleDetailResult?> GetSaleAsync(StoreSaleLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.StoreSale.SaleId, lookup.SaleId, DbType.Int64);
            parameters.Add(Params.StoreSale.ReceiptNumber, lookup.ReceiptNumber, DbType.String, size: StoreLimits.ReceiptNumberMaxLength);
            var sale = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreSaleManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StoreSaleHeaderResult>();
                return header is null ? null : new StoreSaleDetailResult
                {
                    Header = header,
                    Lines = [.. await grid.ReadAsync<StoreSaleLineResult>()],
                    Payments = [.. await grid.ReadAsync<StoreSalePaymentResult>()],
                    Returns = [.. await grid.ReadAsync<StoreSaleReturnResult>()]
                };
            }, CommandType.StoredProcedure);
            return sale;
        }

        /// <summary>
        /// Reads the summary cards of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Sales tab.
        /// Request Flow: IStoreSaleService.GetSalesSummaryAsync() -> IStoreSaleRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counts and adds the sales and the returns of the parish-local days (this month up to today by default).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The figures.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The figures.</returns>
        public async Task<StoreSalesSummaryResult> GetSummaryAsync(StoreSalesPeriodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            var summary = await dapperHandler.QuerySingleAsync<StoreSalesSummaryResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads the sale options of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The tax rate, currency, discount limit and return period the New Sale form needs.
        /// Request Flow: IStoreSaleService.GetSaleOptionsAsync() -> IStoreSaleRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, the user and the role of UserContextData; the procedure decides whether the role may give any discount.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Fifteen through IDapperHandler.QuerySingleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<StoreSaleOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Fifteen);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var options = await dapperHandler.QuerySingleAsync<StoreSaleOptionsResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the items offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The item search of the New Sale form.
        /// Request Flow: IStoreSaleService.SearchSaleItemsAsync() -> IStoreSaleRepository.GetItemsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 30 sellable items (not archived, with a price) that match the search (a short list, unpaged).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The items.
        /// </remarks>
        /// <param name="query">The search and the category.</param>
        /// <returns>The items.</returns>
        public async Task<List<StoreSaleItemResult>> GetItemsAsync(StoreSaleItemQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            var items = await dapperHandler.QueryAsync<StoreSaleItemResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
            return [.. items];
        }

        /// <summary>
        /// Reads the members offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The member search of the New Sale form.
        /// Request Flow: IStoreSaleService.SearchSaleMembersAsync() -> IStoreSaleRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 20 members of the parish whose name, phone or e-mail address starts with the search (a short list, unpaged).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The members.
        /// </remarks>
        /// <param name="query">The search.</param>
        /// <returns>The members.</returns>
        public async Task<List<StoreSaleMemberResult>> GetMembersAsync(StoreSaleMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var members = await dapperHandler.QueryAsync<StoreSaleMemberResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
            return [.. members];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a sale.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Sale form.
        /// Request Flow: IStoreSaleService.SaveSaleAsync() -> IStoreSaleRepository.SaveSaleAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, the user and the role of UserContextData; the procedure checks the items, the stock, the discount and the payments, numbers the receipt, saves the sale and posts the Sale movements in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 and the sale, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The customer, discount, lines, payments, notes and key.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreSaleOutcomeResult> SaveSaleAsync(StoreSaleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var lines = ToLineTable(input.Lines);
            using var payments = ToPaymentTable(input.Payments);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.StoreSale.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.StoreSale.CustomerName, input.CustomerName, DbType.String, size: StoreLimits.CustomerNameMaxLength);
            parameters.Add(Params.StoreSale.DiscountType, input.DiscountType, DbType.Byte);
            parameters.Add(Params.StoreSale.DiscountValue, input.DiscountValue, DbType.Decimal);
            parameters.Add(Params.StoreSale.Notes, input.Notes, DbType.String, size: StoreLimits.SaleNotesMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StoreSale.Lines, lines.AsTableValuedParameter(StoredProcedure.StoreSaleLineType));
            parameters.Add(Params.StoreSale.Payments, payments.AsTableValuedParameter(StoredProcedure.StoreSalePaymentType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreSaleOutcomeResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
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
        /// Builds the table-valued parameter of the lines of a sale (Parish.StoreSaleLineType; each item once, a repeated item is added up).
        /// </summary>
        /// <param name="lines">The lines.</param>
        /// <returns>The table to pass as StoredProcedure.StoreSaleLineType.</returns>
        public static DataTable ToLineTable(IEnumerable<StoreSaleLineDTO> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreSaleLineDTO.ItemId), typeof(int));
            table.Columns.Add(nameof(StoreSaleLineDTO.Quantity), typeof(int));
            foreach (var (itemId, quantity) in lines.GroupBy(line => line.ItemId).Select(group => (ItemId: group.Key, Quantity: group.Sum(line => line.Quantity))))
            {
                table.Rows.Add(itemId, quantity);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of the payments of a sale (Parish.StoreSalePaymentType).
        /// </summary>
        /// <param name="payments">The payments.</param>
        /// <returns>The table to pass as StoredProcedure.StoreSalePaymentType.</returns>
        public static DataTable ToPaymentTable(IEnumerable<StoreSalePaymentDTO> payments)
        {
            ArgumentNullException.ThrowIfNull(payments);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreSalePaymentDTO.Method), typeof(byte));
            table.Columns.Add(nameof(StoreSalePaymentDTO.Amount), typeof(decimal));
            table.Columns.Add(nameof(StoreSalePaymentDTO.Reference), typeof(string));
            foreach (var payment in payments)
            {
                table.Rows.Add(payment.Method, payment.Amount, payment.Reference);
            }

            return table;
        }

        #endregion Helpers
    }
}
