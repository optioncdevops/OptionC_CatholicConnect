namespace CatholicConnect.Diocese.Infrastructure.Interfaces.SupportData
{
    /// <summary>
    /// Repository interface for the Data Acquisition page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_SupportData_Manage calls used by SupportDataService; the diocese is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface ISupportDataRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of one Data Acquisition list with the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of the page for the selected node.
        /// Request Flow: ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The diocese is UserContextData.DioceseId; the paging, search and sort are applied in SQL.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync (page, then total count).
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The list and the paging, search and sort values.</param>
        /// <returns>The page of rows.</returns>
        Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Reads one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a role.
        /// Request Flow: ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync() -> SQL Server.
        /// Validation Details: None; the key DTO was validated before the action ran.
        /// Business Logic: A role of another diocese, a deleted role and an unknown id all read as no row.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row, or null.
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>The row, or null when it is not found.</returns>
        Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add button of the User Role list.
        /// Request Flow: ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy; the procedure checks the name under a lock.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The list and the name.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of the User Role list.
        /// Request Flow: ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role and a role of another diocese.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="input">The list, the row and the name.</param>
        /// <returns>The outcome of the update.</returns>
        Task<SupportDataSaveResult> UpdateSupportDataAsync(SupportDataUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role of the signed-in user's diocese (soft delete) with the diocese's rights of the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the User Role list.
        /// Request Flow: ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the key DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure refuses a global role, a role in use and a role of another diocese.
        /// Repository Interaction: Runs StoredProcedure.SupportDataManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SupportDataSaveStatus.
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
