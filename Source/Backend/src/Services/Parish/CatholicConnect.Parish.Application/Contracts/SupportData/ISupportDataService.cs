namespace CatholicConnect.Parish.Application.Contracts.SupportData
{
    /// <summary>
    /// Service contract for the Data Acquisition screen of the Parish microservice (the seven support lists of the signed-in user's parish).
    /// Acts as the business-logic layer between SupportDataController and ISupportDataRepository.
    /// Responsibility:
    /// - Declares the list, read, option, add, update and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected node (server-side paging, search and sort).
        /// Request Flow: SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the node, paging, search, sort and study level filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit modal.
        /// Request Flow: SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A row of another parish, or a deleted role, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs containing the row.</returns>
        Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        /// <summary>
        /// Returns the study levels of the parish for the Program modal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Study Level select of the Program modal and the study level filter of the Program list.
        /// Request Flow: SupportDataController.GetStudyLevelOptions() -> ISupportDataService.GetStudyLevelOptionListAsync() -> ISupportDataRepository.GetStudyLevelOptionListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded reference list returned whole.
        /// Repository Interaction: Calls ISupportDataRepository.GetStudyLevelOptionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the study levels; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the study levels.</returns>
        Task<ResultArgs> GetStudyLevelOptionListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add modal.
        /// Request Flow: SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a duplicate name, UnprocessableEntity for a study
        /// level that is not of the parish.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the name and, for a program, the study level.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit modal.
        /// Request Flow: SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Forbidden for a global role, UnprocessableEntity for a study level
        /// that is not of the parish, Conflict for a duplicate name.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a program, the study level.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSupportDataAsync(SupportDataUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Forbidden for a global role, Conflict for a row that other records refer to.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
