namespace CatholicConnect.ParishAcutis.Application.Contracts.Parish
{
    /// <summary>
    /// Service contract for the Acutis parish administration of the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Declares the ResultArgs operations of the parish list, form, delete, users and logo screens; implemented by ParishService.
    /// </summary>
    public interface IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the main parishes of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list (server-side paging, search, sort and diocese filter).
        /// Request Flow: ParishController.GetParishes() -> IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls IParishRepository.GetParishListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishListAsync(ParishQueryDTO query);

        /// <summary>
        /// Returns one parish with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: ParishController.GetParish() -> IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown parish (or a mission parish) answers NotFound; no password or hash is returned.
        /// Repository Interaction: Calls IParishRepository.GetParishByIdAsync().
        /// Response Details: Success with the parish; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the parish.</returns>
        Task<ResultArgs> GetParishByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese, country, state, pastor and clergy selects of the parish form.
        /// Request Flow: ParishController.GetParishOptions() -> IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Returns the bounded lists whole; the pastors and clergy are those of the chosen diocese.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="dioceseId">The diocese whose pastors and clergy are listed, or null for none.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetParishOptionsAsync(int? dioceseId);

        /// <summary>
        /// Returns one page of the accounts of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users list (server-side paging, search and sort, no password).
        /// Request Flow: ParishController.GetParishUsers() -> IParishService.GetParishUsersAsync() -> IParishRepository.GetParishUsersAsync().
        /// Validation Details: ParishUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A deleted or unknown parish answers NotFound; no password or hash is ever returned.
        /// Repository Interaction: Calls IParishRepository.GetParishUsersAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The parish, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishUsersAsync(ParishUserQueryDTO query);

        /// <summary>
        /// Returns the logo of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the parish form and list.
        /// Request Flow: ParishController.GetLogo() -> IParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a parish without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishRepository.GetLogoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        Task<ResultArgs> GetParishLogoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishController.SaveParish() -> IParishService.AddParishAsync() -> IParishRepository.AddParishAsync().
        /// Validation Details: ParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes the administrator password, stores the logo under a server-chosen name and maps the procedure outcome to a status and a message.
        /// Repository Interaction: Calls IParishRepository.AddParishAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new parish and its administrator.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddParishAsync(ParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish; its administrator account is kept as it is.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishController.UpdateParish() -> IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync().
        /// Validation Details: ParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Never changes the administrator account (asked for only on an add), stores a new logo, removes the replaced file and maps the outcome.
        /// Repository Interaction: Calls IParishRepository.UpdateParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ParishController.DeleteParish() -> IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success when deleted, NotFound when there is no such parish, Conflict while it has mission parishes, a pastor or clergy, families or members, or other users.
        /// Repository Interaction: Calls IParishRepository.DeleteParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteParishAsync(int id);

        #endregion DELETE Methods
    }
}
