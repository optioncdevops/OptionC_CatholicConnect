namespace CatholicConnect.Event.Infrastructure.Interfaces.SupportData
{
    /// <summary>
    /// Repository interface for the support data of the Event microservice (the eight lists of the signed-in user's parish and the country and state lists).
    /// Repository Responsibility:
    /// - Declares the Event.usp_SupportData_Manage calls used by SupportDataService; the parish is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface ISupportDataRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a support data list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected list.
        /// Request Flow: ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the node, paging, search and sort as given; the procedure copies the default set of the node on its first list; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SupportDataResult.
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Reads one row of a list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync() -> SQL Server.
        /// Validation Details: None; the key DTO was validated before the action ran.
        /// Business Logic: A row of another parish or of another node is not found.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row (SupportDataEditResult), or null.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The row or null.</returns>
        Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        /// <summary>
        /// Reads one page of the global country list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Countries grid (read only).
        /// Request Flow: ISupportDataService.GetCountryListAsync() -> ISupportDataRepository.GetCountryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given; the list is global (dbo.Country), not of the parish.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Six (countries) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CountryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CountryResult>> GetCountryListAsync(CountryQueryDTO query);

        /// <summary>
        /// Reads one page of the global state list, optionally of one country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the States grid (read only).
        /// Request Flow: ISupportDataService.GetStateListAsync() -> ISupportDataRepository.GetStateListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the country filter, paging, search and sort as given; the list is global (dbo.State), not of the parish.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Seven (states) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StateResult.
        /// </remarks>
        /// <param name="query">The country filter, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StateResult>> GetStateListAsync(StateQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the duplicate name in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or the negative SupportDataSaveStatus NameExists.
        /// </remarks>
        /// <param name="input">The node and the name.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a row of another parish or node and a duplicate name.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier of the row to rename.</param>
        /// <param name="input">The node and the new name.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SupportDataSaveResult> UpdateSupportDataAsync(int id, SupportDataDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId; the procedure refuses a row of another parish or node and a row that a foreign key refers to.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
