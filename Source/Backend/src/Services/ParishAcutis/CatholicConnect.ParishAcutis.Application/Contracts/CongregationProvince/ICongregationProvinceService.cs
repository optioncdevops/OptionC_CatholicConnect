namespace CatholicConnect.ParishAcutis.Application.Contracts.CongregationProvince
{
    /// <summary>
    /// Service contract of the provinces of the congregation master (the Provinces tab of the Acutis congregation form).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Provinces tab and maps the procedure outcomes to the catalog messages.
    /// </summary>
    public interface ICongregationProvinceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the provinces of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Provinces tab list (server-side paging, search and sort).
        /// Request Flow: CongregationProvinceController.GetProvinces() -> ICongregationProvinceService.GetProvinceListAsync() -> ICongregationProvinceRepository.GetProvinceListAsync().
        /// Validation Details: CongregationProvinceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationProvinceRepository.GetProvinceListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The congregation, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetProvinceListAsync(CongregationProvinceQueryDTO query);

        /// <summary>
        /// Returns one province.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the province form.
        /// Request Flow: CongregationProvinceController.GetProvince() -> ICongregationProvinceService.GetProvinceByIdAsync() -> ICongregationProvinceRepository.GetProvinceByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown province answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationProvinceRepository.GetProvinceByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>ResultArgs containing the province.</returns>
        Task<ResultArgs> GetProvinceByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a province to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the Provinces tab.
        /// Request Flow: CongregationProvinceController.SaveProvince() -> ICongregationProvinceService.AddProvinceAsync() -> ICongregationProvinceRepository.AddProvinceAsync().
        /// Validation Details: CongregationProvinceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Created with the new id and "Saved Successfully.", NotFound for an unknown congregation, Conflict for a used name,
        /// UnprocessableEntity for a country or state that is not valid.
        /// Repository Interaction: Calls ICongregationProvinceRepository.AddProvinceAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The congregation and the values of the new province.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddProvinceAsync(CongregationProvinceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a province.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the Provinces tab.
        /// Request Flow: CongregationProvinceController.UpdateProvince() -> ICongregationProvinceService.UpdateProvinceAsync() -> ICongregationProvinceRepository.UpdateProvinceAsync().
        /// Validation Details: CongregationProvinceUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Updated Successfully.", NotFound, Conflict for a used name, UnprocessableEntity for a country or state that is not valid.
        /// Repository Interaction: Calls ICongregationProvinceRepository.UpdateProvinceAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProvinceAsync(CongregationProvinceUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Provinces tab.
        /// Request Flow: CongregationProvinceController.DeleteProvince() -> ICongregationProvinceService.DeleteProvinceAsync() -> ICongregationProvinceRepository.DeleteProvinceAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted Successfully.", NotFound, Conflict while a diocese uses the province.
        /// Repository Interaction: Calls ICongregationProvinceRepository.DeleteProvinceAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteProvinceAsync(int id);

        #endregion DELETE Methods
    }
}
