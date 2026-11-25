namespace CatholicConnect.ParishAcutis.Application.Contracts.Congregation
{
    /// <summary>
    /// Service contract of the congregation master of the Acutis portal (Religious Congregations, decision RC2: one global master written only by ParishAcutis).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Congregations screens, stores and removes the logo files under the service file root and maps the procedure outcomes
    ///   to the catalog messages.
    /// </summary>
    public interface ICongregationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregation master.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregations list (server-side paging, search, sort, type, right and active filters).
        /// Request Flow: CongregationController.GetCongregations() -> ICongregationService.GetCongregationListAsync() -> ICongregationRepository.GetCongregationListAsync().
        /// Validation Details: CongregationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the validator owns the limits).
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCongregationListAsync(CongregationQueryDTO query);

        /// <summary>
        /// Returns one congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the congregation form.
        /// Request Flow: CongregationController.GetCongregation() -> ICongregationService.GetCongregationByIdAsync() -> ICongregationRepository.GetCongregationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown congregation answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs containing the congregation.</returns>
        Task<ResultArgs> GetCongregationByIdAsync(int id);

        /// <summary>
        /// Returns the matching active congregations and the live dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The Link To Existing picker of the review page and the home diocese select of the form.
        /// Request Flow: CongregationController.GetCongregationOptions() -> ICongregationService.GetCongregationOptionsAsync() -> ICongregationRepository.GetCongregationOptionsAsync().
        /// Validation Details: CongregationOptionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: At most PageSize congregations by name prefix; never the whole master.
        /// Repository Interaction: Calls ICongregationRepository.GetCongregationOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the search text and the page size.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetCongregationOptionsAsync(CongregationOptionQueryDTO query);

        /// <summary>
        /// Returns the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the congregation form.
        /// Request Flow: CongregationController.GetCongregationLogo() -> ICongregationService.GetCongregationLogoAsync() -> ICongregationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a congregation without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls ICongregationRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        Task<ResultArgs> GetCongregationLogoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation to the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: CongregationController.SaveCongregation() -> ICongregationService.AddCongregationAsync() -> ICongregationRepository.AddCongregationAsync().
        /// Validation Details: CongregationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a name used in the type, UnprocessableEntity for a home
        /// diocese or country that is not valid.
        /// Repository Interaction: Calls ICongregationRepository.AddCongregationAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new congregation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddCongregationAsync(CongregationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: CongregationController.UpdateCongregation() -> ICongregationService.UpdateCongregationAsync() -> ICongregationRepository.UpdateCongregationAsync().
        /// Validation Details: CongregationUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Updated Successfully.", NotFound, Conflict for a used name or a type change while present in a diocese,
        /// UnprocessableEntity for a home diocese or country that is not valid.
        /// Repository Interaction: Calls ICongregationRepository.UpdateCongregationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCongregationAsync(CongregationUpdateDTO input);

        /// <summary>
        /// Stores an uploaded logo and records it for the congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the form.
        /// Request Flow: CongregationController.SaveCongregationLogo() -> ICongregationService.SaveCongregationLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and ICongregationRepository.SetLogoAsync().
        /// Validation Details: CongregationLogoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls ICongregationRepository.SetLogoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest without a file; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The congregation and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveCongregationLogoAsync(CongregationLogoDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: CongregationController.DeleteCongregation() -> ICongregationService.DeleteCongregationAsync() -> ICongregationRepository.DeleteCongregationAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted Successfully." and the logo file removed; NotFound; Conflict while a diocese or a province uses it.
        /// Repository Interaction: Calls ICongregationRepository.DeleteCongregationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCongregationAsync(int id);

        /// <summary>
        /// Removes the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo removal of the form.
        /// Request Flow: CongregationController.DeleteCongregationLogo() -> ICongregationService.DeleteCongregationLogoAsync() -> ICongregationRepository.ClearLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a congregation without a logo answers NotFound.
        /// Repository Interaction: Calls ICongregationRepository.ClearLogoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCongregationLogoAsync(int id);

        #endregion DELETE Methods
    }
}
