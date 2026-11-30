namespace CatholicConnect.Parish.Application.Contracts.StoreReturn
{
    /// <summary>
    /// Business-logic contract of the returns and refunds of the Virtual Store (feature 121) for the Parish microservice. Every method answers a ResultArgs with an explicit
    /// StatusCode and StatusMessage; the parish and the user are the token's (UserContextData). The user who saves a return is the approver of its refund.
    /// </summary>
    public interface IStoreReturnService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Returns tab.
        /// Request Flow: StoreReturnController.GetReturns() -> IStoreReturnService.GetReturnsAsync() -> IStoreReturnRepository.GetReturnsAsync().
        /// Validation Details: StoreReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page with the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReturnsAsync(StoreReturnQueryDTO query);

        /// <summary>
        /// Returns one return with its lines.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a return.
        /// Request Flow: StoreReturnController.GetReturn() -> IStoreReturnService.GetReturnAsync() -> IStoreReturnRepository.GetReturnAsync().
        /// Validation Details: StoreReturnIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The return of the signed-in parish only; another parish's return is not found.
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnAsync().
        /// Response Details: Success with the return; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The return.</param>
        /// <returns>ResultArgs containing the return.</returns>
        Task<ResultArgs> GetReturnAsync(StoreReturnIdDTO input);

        /// <summary>
        /// Returns the sale a return starts from.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Return form: find the sale by receipt number and show what can still be returned.
        /// Request Flow: StoreReturnController.GetSaleForReturn() -> IStoreReturnService.GetSaleForReturnAsync() -> IStoreSaleRepository.GetSaleAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale of the signed-in parish only.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSaleAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        Task<ResultArgs> GetSaleForReturnAsync(StoreSaleLookupDTO lookup);

        /// <summary>
        /// Returns the returns list as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Returns tab.
        /// Request Flow: StoreReturnController.ExportReturns() -> IStoreReturnService.ExportReturnsAsync() -> IStoreReturnRepository.GetReturnsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused.
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportReturnsAsync(StoreReturnQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a return and its refund.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Return form.
        /// Request Flow: StoreReturnController.SaveReturn() -> IStoreReturnService.SaveReturnAsync() -> IStoreReturnRepository.SaveReturnAsync().
        /// Validation Details: StoreReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure applies the return period, the returnable quantities and the restock in one transaction; maps the outcome to a status code and a catalog message.
        /// Repository Interaction: Calls IStoreReturnRepository.SaveReturnAsync().
        /// Response Details: Created with "Return Recorded Successfully." and the return; UnAuthorized; NotFound; Conflict (key reused); UnprocessableEntity (period, quantity, method or reason); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sale, reason, refund method, lines, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveReturnAsync(StoreReturnDTO input);

        #endregion POST Methods
    }
}
