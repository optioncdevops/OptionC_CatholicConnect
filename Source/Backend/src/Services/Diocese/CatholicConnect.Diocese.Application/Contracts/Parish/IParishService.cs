namespace CatholicConnect.Diocese.Application.Contracts.Parish
{
    /// <summary>
    /// Service contract for the parishes of the signed-in user's diocese.
    /// Acts as the business-logic layer between ParishController and IParishRepository.
    /// </summary>
    public interface IParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list and the parish grid of a vicariate (paged, sorted and searched on the server).
        /// Request Flow: ParishController.GetParishes() -> IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync().
        /// Validation Details: ParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IParishRepository.GetParishListAsync().
        /// Response Details: ResultArgs with a PagedResult of ParishBaseResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishListAsync(ParishQueryDTO query);

        /// <summary>
        /// Returns one parish of the diocese with its mission parishes, administrator and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish edit form and the parish profile.
        /// Request Flow: ParishController.GetParish() -> IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish of another diocese, or a deleted one, answers NotFound; no password is ever returned.
        /// Repository Interaction: Calls IParishRepository.GetParishByIdAsync().
        /// Response Details: ResultArgs with a ParishDetailResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing the parish details.</returns>
        Task<ResultArgs> GetParishByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate, pastor, clergy, country and state lists and tell the form whether the Id is typed.
        /// Request Flow: ParishController.GetParishOptions() -> IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None besides wrapping the lists.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync().
        /// Response Details: ResultArgs with a ParishOptionsResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetParishOptionsAsync();

        /// <summary>
        /// Returns the logo of a parish of the signed-in user's diocese as an image file.
        /// </summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult, or the refusal.</returns>
        Task<ResultArgs> GetParishLogoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ParishController.SaveParish() -> IParishService.AddParishAsync() -> IParishRepository.AddParishAsync().
        /// Validation Details: ParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes the administrator's password; duplicates are Conflict; a missing code, an invalid vicariate, state, pastor or
        /// clergy is UnprocessableEntity.
        /// Repository Interaction: Calls IParishRepository.AddParishAsync().
        /// Response Details: ResultArgs with Created and the new id, UnAuthorized, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddParishAsync(ParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish of the diocese; its administrator account is kept as it is.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishController.UpdateParish() -> IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync().
        /// Validation Details: ParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Never changes the administrator account (asked for only on an add).
        /// Repository Interaction: Calls IParishRepository.UpdateParishAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input);

        /// <summary>
        /// Stores the logo of a parish of the signed-in user's diocese, replacing the previous one.
        /// </summary>
        /// <param name="input">The parish and the logo image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveParishLogoAsync(ParishLogoDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish of the diocese (soft delete) and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ParishController.DeleteParish() -> IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish with mission parishes answers Conflict.
        /// Repository Interaction: Calls IParishRepository.DeleteParishAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteParishAsync(int id);

        /// <summary>
        /// Removes the logo of a parish of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteParishLogoAsync(int id);

        #endregion DELETE Methods
    }
}
