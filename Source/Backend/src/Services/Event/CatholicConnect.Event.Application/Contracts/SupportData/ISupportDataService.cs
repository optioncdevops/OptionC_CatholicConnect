namespace CatholicConnect.Event.Application.Contracts.SupportData
{
    /// <summary>
    /// Service contract for the support data of the Event microservice (the eight lists of the signed-in user's parish and the read-only country and state lists).
    /// Acts as the business-logic layer between SupportDataController and ISupportDataRepository.
    /// Responsibility:
    /// - Declares the list, read, add, update and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected list (server-side paging, search and sort).
        /// Request Flow: SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the node, paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query);

        /// <summary>
        /// Returns one row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A row of another parish or of another node answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs containing the row.</returns>
        Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        /// <summary>
        /// Returns one page of the global country list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Countries grid (read only).
        /// Request Flow: SupportDataController.GetCountries() -> ISupportDataService.GetCountryListAsync() -> ISupportDataRepository.GetCountryListAsync().
        /// Validation Details: CountryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query);

        /// <summary>
        /// Returns one page of the global state list, optionally of one country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the States grid (read only).
        /// Request Flow: SupportDataController.GetStates() -> ISupportDataService.GetStateListAsync() -> ISupportDataRepository.GetStateListAsync().
        /// Validation Details: StateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the country filter, paging, search and sort on as given.
        /// Repository Interaction: Calls ISupportDataRepository.GetStateListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The country filter, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStateListAsync(StateQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a duplicate name.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node and the name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for a row of another parish or node, Conflict for a duplicate name.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the row to rename.</param>
        /// <param name="input">The node and the new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSupportDataAsync(int id, SupportDataDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Conflict for a row that other records refer to.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
