namespace CatholicConnect.Parish.Application.Contracts.StoreSale
{
    /// <summary>
    /// Business-logic contract of the physical sales of the Virtual Store (feature 120) for the Parish microservice. Every method answers a ResultArgs with an explicit
    /// StatusCode and StatusMessage; the parish, the user and the role are the token's (UserContextData).
    /// </summary>
    public interface IStoreSaleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sales history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sales History tab.
        /// Request Flow: StoreSaleController.GetSales() -> IStoreSaleService.GetSalesAsync() -> IStoreSaleRepository.GetSalesAsync().
        /// Validation Details: StoreSaleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSalesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSalesAsync(StoreSaleQueryDTO query);

        /// <summary>
        /// Returns one sale with its lines, payments and returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt and its reprint.
        /// Request Flow: StoreSaleController.GetSale() -> IStoreSaleService.GetSaleAsync() -> IStoreSaleRepository.GetSaleAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale of the signed-in parish only; another parish's sale is not found.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSaleAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        Task<ResultArgs> GetSaleAsync(StoreSaleLookupDTO lookup);

        /// <summary>
        /// Returns the summary cards of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Sales tab.
        /// Request Flow: StoreSaleController.GetSalesSummary() -> IStoreSaleService.GetSalesSummaryAsync() -> IStoreSaleRepository.GetSummaryAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSummaryAsync().
        /// Response Details: Success with the figures; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the figures.</returns>
        Task<ResultArgs> GetSalesSummaryAsync(StoreSalesPeriodQueryDTO query);

        /// <summary>
        /// Returns the sale options of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The tax rate, currency, discount limit and return period of the New Sale form.
        /// Request Flow: StoreSaleController.GetSaleOptions() -> IStoreSaleService.GetSaleOptionsAsync() -> IStoreSaleRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure decides from the role of the caller whether any discount is allowed.
        /// Repository Interaction: Calls IStoreSaleRepository.GetOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetSaleOptionsAsync();

        /// <summary>
        /// Returns the items offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The item search of the New Sale form.
        /// Request Flow: StoreSaleController.SearchSaleItems() -> IStoreSaleService.SearchSaleItemsAsync() -> IStoreSaleRepository.GetItemsAsync().
        /// Validation Details: StoreSaleItemQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetItemsAsync().
        /// Response Details: Success with the items; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search and the category.</param>
        /// <returns>ResultArgs containing the items.</returns>
        Task<ResultArgs> SearchSaleItemsAsync(StoreSaleItemQueryDTO query);

        /// <summary>
        /// Returns the members offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The member search of the New Sale form.
        /// Request Flow: StoreSaleController.SearchSaleMembers() -> IStoreSaleService.SearchSaleMembersAsync() -> IStoreSaleRepository.GetMembersAsync().
        /// Validation Details: StoreSaleMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetMembersAsync().
        /// Response Details: Success with the members; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search.</param>
        /// <returns>ResultArgs containing the members.</returns>
        Task<ResultArgs> SearchSaleMembersAsync(StoreSaleMemberQueryDTO query);

        /// <summary>
        /// Returns the sales history as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Sales History tab.
        /// Request Flow: StoreSaleController.ExportSales() -> IStoreSaleService.ExportSalesAsync() -> IStoreSaleRepository.GetSalesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreSaleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSalesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportSalesAsync(StoreSaleQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a sale.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Sale form.
        /// Request Flow: StoreSaleController.SaveSale() -> IStoreSaleService.SaveSaleAsync() -> IStoreSaleRepository.SaveSaleAsync().
        /// Validation Details: StoreSaleDTOValidator ran before the action (one to 100 different items, quantities, the discount, one payment for each method, the key); the request must carry a user.
        /// Business Logic: The procedure applies the stock, the discount limit of the role, tax and payment rules in one transaction; maps the outcome to a status code and a catalog message.
        /// Repository Interaction: Calls IStoreSaleRepository.SaveSaleAsync().
        /// Response Details: Created with "Sale Completed Successfully." and the sale; UnAuthorized; NotFound; Conflict (key reused); UnprocessableEntity (discount, payment, stock or item); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The customer, discount, lines, payments, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSaleAsync(StoreSaleDTO input);

        #endregion POST Methods
    }
}
