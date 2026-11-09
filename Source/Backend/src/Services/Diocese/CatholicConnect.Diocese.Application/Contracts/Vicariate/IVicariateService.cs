namespace CatholicConnect.Diocese.Application.Contracts.Vicariate
{
    /// <summary>
    /// Service contract for the vicariates of the signed-in user's diocese.
    /// Acts as the business-logic layer between VicariateController and IVicariateRepository.
    /// </summary>
    public interface IVicariateService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: The vicariate list (paged, sorted and searched on the server).
        /// Request Flow: VicariateController.GetVicariates() -> IVicariateService.GetVicariateListAsync() -> IVicariateRepository.GetVicariateListAsync().
        /// Validation Details: VicariateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateListAsync().
        /// Response Details: ResultArgs with a PagedResult of VicariateBaseResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetVicariateListAsync(VicariateQueryDTO query);

        /// <summary>
        /// Returns one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate edit form.
        /// Request Flow: VicariateController.GetVicariate() -> IVicariateService.GetVicariateByIdAsync() -> IVicariateRepository.GetVicariateByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A vicariate of another diocese, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateByIdAsync().
        /// Response Details: ResultArgs with a VicariateResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>ResultArgs containing the vicariate.</returns>
        Task<ResultArgs> GetVicariateByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the vicariate form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicar General list and tell the form whether the Id is typed.
        /// Request Flow: VicariateController.GetVicariateOptions() -> IVicariateService.GetVicariateOptionsAsync() -> IVicariateRepository.GetVicariateOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None besides wrapping the lists.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync().
        /// Response Details: ResultArgs with a VicariateOptionsResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetVicariateOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a vicariate to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: VicariateController.SaveVicariate() -> IVicariateService.AddVicariateAsync() -> IVicariateRepository.AddVicariateAsync().
        /// Validation Details: VicariateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Duplicate code, name or e-mail is Conflict; a missing code (manual codes) or an invalid vicar is UnprocessableEntity.
        /// Repository Interaction: Calls IVicariateRepository.AddVicariateAsync().
        /// Response Details: ResultArgs with Created and the new id, UnAuthorized, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new vicariate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddVicariateAsync(VicariateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: VicariateController.UpdateVicariate() -> IVicariateService.UpdateVicariateAsync() -> IVicariateRepository.UpdateVicariateAsync().
        /// Validation Details: VicariateUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, plus NotFound for a vicariate outside the diocese.
        /// Repository Interaction: Calls IVicariateRepository.UpdateVicariateAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateVicariateAsync(VicariateUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a vicariate of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: VicariateController.DeleteVicariate() -> IVicariateService.DeleteVicariateAsync() -> IVicariateRepository.DeleteVicariateAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A vicariate outside the diocese answers NotFound.
        /// Repository Interaction: Calls IVicariateRepository.DeleteVicariateAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteVicariateAsync(int id);

        #endregion DELETE Methods
    }
}
