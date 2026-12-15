namespace CatholicConnect.Parish.Application.Contracts.ParishProfile
{
    /// <summary>
    /// Service contract for the Parish profile pages of the Parish microservice (the profile, its edit with the logo, the pastors). Acts as the
    /// business-logic layer between ParishProfileController and IParishProfileRepository.
    /// Responsibility:
    /// - Declares the profile, options, logo, update and pastors methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IParishProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the parish of the signed-in user with its clergy, mission parishes office timings, mass schedule, ministries and staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish page and the edit form.
        /// Request Flow: ParishProfileController.GetProfile() -> IParishProfileService.GetProfileAsync() -> IParishProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that is gone answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishProfileRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the lists of the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate, Parish Priest, Pastors, clergy, Country and State selects.
        /// Request Flow: ParishProfileController.GetOptions() -> IParishProfileService.GetOptionsAsync() -> IParishProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IParishProfileRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the logo of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Parish page and the edit form; the browser never receives a path.
        /// Request Flow: ParishProfileController.GetLogo() -> IParishProfileService.GetLogoAsync() -> IParishProfileRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a parish without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishProfileRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetLogoAsync();

        /// <summary>
        /// Returns the current parish priest and clergy of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Our Pastors page.
        /// Request Flow: ParishProfileController.GetPastors() -> IParishProfileService.GetPastorsAsync() -> IParishProfileRepository.GetPastorsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded list returned whole; the history of past pastors is deferred.
        /// Repository Interaction: Calls IParishProfileRepository.GetPastorsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the clergy; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the clergy.</returns>
        Task<ResultArgs> GetPastorsAsync();

        /// <summary>
        /// Returns the cluster of the parish with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only Cluster card of the Parish page.
        /// Request Flow: ParishProfileController.GetParishCluster() -> IParishProfileService.GetClusterAsync() -> IParishProfileRepository.GetClusterAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish in no cluster is a normal answer (Cluster null); clusters are kept by the Diocese portal.
        /// Repository Interaction: Calls IParishProfileRepository.GetClusterAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the card; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cluster card.</returns>
        Task<ResultArgs> GetClusterAsync();

        /// <summary>
        /// Returns one page of the pastor history of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor History grid of the Parish page.
        /// Request Flow: ParishProfileController.GetPastorHistory() -> IParishProfileService.GetPastorHistoryAsync() -> IParishProfileRepository.GetPastorHistoryAsync().
        /// Validation Details: PastorHistoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The postings of priests to the parish, paged, searched and sorted on the server, newest first by default.
        /// Repository Interaction: Calls IParishProfileRepository.GetPastorHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of PastorHistoryResult.</returns>
        Task<ResultArgs> GetPastorHistoryAsync(PastorHistoryQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the profile of the signed-in user's parish, with a new or removed logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: ParishProfileController.UpdateParish() -> IParishProfileService.UpdateParishAsync() -> IFileHandlerService.SaveFileAsAsync() and IParishProfileRepository.UpdateParishAsync().
        /// Validation Details: ParishProfileUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new logo under a server-chosen name before the save, maps the procedure outcome (Success "Updated Successfully.", NotFound, Conflict for the e-mail,
        /// UnprocessableEntity for the vicariate, the state or the clergy) and removes the previous logo after a successful replacement or removal, or the new file after a failure.
        /// Repository Interaction: Calls IParishProfileRepository.UpdateParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateParishAsync(ParishProfileUpdateDTO input);

        #endregion PUT Methods
    }
}
