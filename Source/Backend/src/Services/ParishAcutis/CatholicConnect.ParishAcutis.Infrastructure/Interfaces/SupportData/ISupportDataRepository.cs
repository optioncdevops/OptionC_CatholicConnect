namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.SupportData
{
    /// <summary>
    /// Repository interface for the Data Acquisition screen of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_SupportData_Manage calls used by SupportDataService; only Result DTOs leave this layer.
    /// </summary>
    public interface ISupportDataRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected node.
        /// Request Flow: ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the node, paging, search, sort and country filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SupportDataResult.
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Reads one row of a node.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit modal.
        /// Request Flow: ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync() -> SQL Server.
        /// Validation Details: None; the key DTO was validated before the action ran.
        /// Business Logic: A deleted role, or a role the node does not show, is not found.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row (SupportDataEditResult), or null.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The row or null.</returns>
        Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        /// <summary>
        /// Reads the countries of the country select of the State modal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country select of the State modal and the country filter of the State list.
        /// Request Flow: ISupportDataService.GetCountryOptionListAsync() -> ISupportDataRepository.GetCountryOptionListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries by name; a bounded list (about 230 rows) returned whole.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Six (country options) through IDapperHandler.QueryAsync.
        /// Response Details: The countries.
        /// </remarks>
        /// <returns>The countries.</returns>
        Task<List<SupportDataBaseResult>> GetCountryOptionListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a node.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add modal.
        /// Request Flow: ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure checks the duplicate name and the country in one transaction.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The node, the name and, for a state, the country.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a node.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit modal.
        /// Request Flow: ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a system role, a role of another type and a duplicate name.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a state, the country.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SupportDataSaveResult> UpdateSupportDataAsync(SupportDataUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a node.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a system role, a role of another type and a row in use.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
