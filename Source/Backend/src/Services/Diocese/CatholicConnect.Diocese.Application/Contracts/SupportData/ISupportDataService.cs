namespace CatholicConnect.Diocese.Application.Contracts.SupportData
{
    /// <summary>
    /// Service contract for the Data Acquisition page of the Diocese microservice (the roles of the signed-in user's diocese and four global lookup lists, read only).
    /// Acts as the business-logic layer between SupportDataController and ISupportDataRepository.
    /// Responsibility:
    /// - Declares the list, read and write methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of one Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of the page for the selected node.
        /// Request Flow: SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The diocese comes from the token; the paging, search and sort values are passed on as they arrive.
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The list and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page of rows.</returns>
        Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a role.
        /// Request Flow: SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role of another diocese, a deleted role and an unknown id answer NotFound.
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the row; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>ResultArgs containing the row.</returns>
        Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add button of the User Role list.
        /// Request Flow: SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role list is written: any other list answers Forbidden before data is touched; a duplicate name answers Conflict.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The list and the name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of the User Role list.
        /// Request Flow: SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role list is written (Forbidden otherwise); a global role answers Forbidden, a role of another diocese or an unknown id NotFound, a duplicate name Conflict.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The list, the row and the name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSupportDataAsync(SupportDataUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the User Role list.
        /// Request Flow: SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the User Role list is written (Forbidden otherwise); a global role answers Forbidden, a role of another diocese or an unknown id NotFound, a role held by a live account Conflict.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The list and the row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
