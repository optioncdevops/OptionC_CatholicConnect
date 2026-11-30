namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreSale
{
    /// <summary>
    /// Data-access contract of the physical sales of the Virtual Store (feature 120) for the Parish microservice: the sales history, one sale with its lines, payments and
    /// returns, the summary cards, the options of the New Sale form (settings of the caller, items, members) and the new sale. Every call is scoped to the parish and the
    /// user of UserContextData.
    /// </summary>
    public interface IStoreSaleRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Three.
        /// Response Details: A PagedResult of StoreSaleRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreSaleRowResult>> GetSalesAsync(StoreSaleQueryDTO query);

        /// <summary>
        /// Reads one sale with its lines, payments and returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt, its reprint and the return form.
        /// Request Flow: IStoreSaleService.GetSaleAsync() -> IStoreSaleRepository.GetSaleAsync() -> SQL Server.
        /// Validation Details: None; the lookup DTO was validated before the action ran.
        /// Business Logic: The sale of the parish found by identifier or receipt number, with the store details of the receipt.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Two.
        /// Response Details: The detail, or null when the parish has no such sale.
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>The sale, or null.</returns>
        Task<StoreSaleDetailResult?> GetSaleAsync(StoreSaleLookupDTO lookup);

        /// <summary>
        /// Reads the summary cards of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Sales tab.
        /// Request Flow: IStoreSaleService.GetSalesSummaryAsync() -> IStoreSaleRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Counts and adds the sales and the returns of the parish-local days (this month up to today by default).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Four.
        /// Response Details: The figures.
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>The figures.</returns>
        Task<StoreSalesSummaryResult> GetSummaryAsync(StoreSalesPeriodQueryDTO query);

        /// <summary>
        /// Reads the sale options of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The tax rate, currency, discount limit and return period the New Sale form needs.
        /// Request Flow: IStoreSaleService.GetSaleOptionsAsync() -> IStoreSaleRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, the user and the role of UserContextData; the procedure decides whether the role may give any discount.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Fifteen.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        Task<StoreSaleOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the items offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The item search of the New Sale form.
        /// Request Flow: IStoreSaleService.SearchSaleItemsAsync() -> IStoreSaleRepository.GetItemsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 30 sellable items (not archived, with a price) that match the search (a short list, unpaged).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Five.
        /// Response Details: The items.
        /// </remarks>
        /// <param name="query">The search and the category.</param>
        /// <returns>The items.</returns>
        Task<List<StoreSaleItemResult>> GetItemsAsync(StoreSaleItemQueryDTO query);

        /// <summary>
        /// Reads the members offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The member search of the New Sale form.
        /// Request Flow: IStoreSaleService.SearchSaleMembersAsync() -> IStoreSaleRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 20 members of the parish whose name, phone or e-mail address starts with the search (a short list, unpaged).
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Six.
        /// Response Details: The members.
        /// </remarks>
        /// <param name="query">The search.</param>
        /// <returns>The members.</returns>
        Task<List<StoreSaleMemberResult>> GetMembersAsync(StoreSaleMemberQueryDTO query);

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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.One.
        /// Response Details: The outcome row: 1 and the sale, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The customer, discount, lines, payments, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreSaleOutcomeResult> SaveSaleAsync(StoreSaleDTO input);

        #endregion POST Methods
    }
}
