namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreReturn
{
    /// <summary>
    /// Data-access contract of the returns and refunds of the Virtual Store (feature 121) for the Parish microservice: the returns list, one return and the new return. Every call
    /// is scoped to the parish and the user of UserContextData.
    /// </summary>
    public interface IStoreReturnRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Eight.
        /// Response Details: A StoreReturnListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page, the total count and the totals.</returns>
        Task<StoreReturnListResult> GetReturnsAsync(StoreReturnQueryDTO query);

        /// <summary>
        /// Reads one return with its lines.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a return.
        /// Request Flow: IStoreReturnService.GetReturnAsync() -> IStoreReturnRepository.GetReturnAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The return of the parish with its lines.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Nine.
        /// Response Details: The detail, or null when the parish has no such return.
        /// </remarks>
        /// <param name="input">The return.</param>
        /// <returns>The return, or null.</returns>
        Task<StoreReturnDetailResult?> GetReturnAsync(StoreReturnIdDTO input);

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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Seven.
        /// Response Details: The outcome row: 1 and the return, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The sale, reason, refund method, lines, notes and key.</param>
        /// <returns>The outcome.</returns>
        Task<StoreReturnOutcomeResult> SaveReturnAsync(StoreReturnDTO input);

        #endregion POST Methods
    }
}
