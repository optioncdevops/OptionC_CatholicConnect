namespace CatholicConnect.ParishAcutis.Application.Contracts.Diocese
{
    /// <summary>
    /// Service contract for the Acutis diocese administration of the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Declares the ResultArgs operations of the diocese list, form, delete and users screens; implemented by DioceseService.
    /// </summary>
    public interface IDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese list (server-side paging, search, sort and closed filter).
        /// Request Flow: DioceseController.GetDioceses() -> IDioceseService.GetDioceseListAsync() -> IDioceseRepository.GetDioceseListAsync().
        /// Validation Details: DioceseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDioceseListAsync(DioceseQueryDTO query);

        /// <summary>
        /// Returns one diocese with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese edit form.
        /// Request Flow: DioceseController.GetDiocese() -> IDioceseService.GetDioceseByIdAsync() -> IDioceseRepository.GetDioceseByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown diocese answers NotFound; no password or hash is returned.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseByIdAsync().
        /// Response Details: Success with the diocese; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs containing the diocese.</returns>
        Task<ResultArgs> GetDioceseByIdAsync(int id);

        /// <summary>
        /// Returns the country and state lists of the diocese form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the diocese form.
        /// Request Flow: DioceseController.GetDioceseOptions() -> IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Returns the bounded lists whole.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetDioceseOptionsAsync();

        /// <summary>
        /// Returns one page of the portal users of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Diocese Users list (server-side paging, search and sort, no password).
        /// Request Flow: DioceseController.GetDioceseUsers() -> IDioceseService.GetDioceseUsersAsync() -> IDioceseRepository.GetDioceseUsersAsync().
        /// Validation Details: DioceseUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A deleted or unknown diocese answers NotFound.
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseUsersAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The diocese, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDioceseUsersAsync(DioceseUserQueryDTO query);

        /// <summary>
        /// Returns the logo of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the diocese form and list.
        /// Request Flow: DioceseController.GetLogo() -> IDioceseService.GetDioceseLogoAsync() -> IDioceseRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a diocese without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        Task<ResultArgs> GetDioceseLogoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DioceseController.SaveDiocese() -> IDioceseService.AddDioceseAsync() -> IDioceseRepository.AddDioceseAsync().
        /// Validation Details: DioceseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes the administrator password, stores the logo under a server-chosen name and maps the procedure outcome to a status and message.
        /// Repository Interaction: Calls IDioceseRepository.AddDioceseAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new diocese and its administrator.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddDioceseAsync(DioceseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese; its administrator account is kept as it is.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DioceseController.UpdateDiocese() -> IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync().
        /// Validation Details: DioceseUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Never changes the administrator account (asked for only on an add), stores a new logo and removes the replaced or removed one, and maps the outcome.
        /// Repository Interaction: Calls IDioceseRepository.UpdateDioceseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDioceseAsync(DioceseUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: DioceseController.DeleteDiocese() -> IDioceseService.DeleteDioceseAsync() -> IDioceseRepository.DeleteDioceseAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Refused with a Conflict while the diocese has parishes, vicariates or other users; otherwise soft deletes the diocese and its administrator only.
        /// Repository Interaction: Calls IDioceseRepository.DeleteDioceseAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDioceseAsync(int id);

        #endregion DELETE Methods
    }
}
