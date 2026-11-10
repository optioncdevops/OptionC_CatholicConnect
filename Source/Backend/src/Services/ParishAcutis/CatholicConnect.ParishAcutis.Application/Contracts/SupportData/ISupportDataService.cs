namespace CatholicConnect.ParishAcutis.Application.Contracts.SupportData
{
    /// <summary>
    /// Service contract for the Data Acquisition screen of the ParishAcutis microservice (Diocese Role, Parish Role, Country, State).
    /// Acts as the business-logic layer between SupportDataController and ISupportDataRepository.
    /// Responsibility:
    /// - Declares the list, read, add, rename and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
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
        /// Business Logic: Passes the node, paging, search, sort and country filter on as given (the validator owns the limits).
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
        /// Business Logic: A deleted role, or a role the node does not show, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs containing the row.</returns>
        Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key);

        /// <summary>
        /// Returns the countries of the State modal select.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country select of the State modal and the country filter of the State list.
        /// Request Flow: SupportDataController.GetCountryOptions() -> ISupportDataService.GetCountryOptionListAsync() -> ISupportDataRepository.GetCountryOptionListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded reference list returned whole.
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryOptionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the countries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the countries.</returns>
        Task<ResultArgs> GetCountryOptionListAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add modal.
        /// Request Flow: SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict with the "{node} Already Exists." text for a
        /// duplicate name, UnprocessableEntity for a country that is not valid.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the name and, for a state, the country.</param>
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
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Forbidden for a system role, UnprocessableEntity for a role of
        /// another type or a country that is not valid, Conflict for a duplicate name or for a state in use that would move to another country.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a state, the country.</param>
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
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Forbidden for a system role, UnprocessableEntity for a role of another
        /// type, Conflict with the "{node} Is In Use" text for a row that other records refer to.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key);

        #endregion DELETE Methods
    }
}
