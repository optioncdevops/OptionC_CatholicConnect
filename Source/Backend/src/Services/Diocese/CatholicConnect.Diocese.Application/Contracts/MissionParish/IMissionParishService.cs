namespace CatholicConnect.Diocese.Application.Contracts.MissionParish
{
    /// <summary>
    /// Service contract for the mission parishes of the signed-in user's diocese.
    /// Acts as the business-logic layer between MissionParishController and IMissionParishRepository.
    /// </summary>
    public interface IMissionParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The mission parish list (paged, sorted and searched on the server, filtered by parish).
        /// Request Flow: MissionParishController.GetMissionParishes() -> IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishListAsync().
        /// Response Details: ResultArgs with a PagedResult of MissionParishBaseResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMissionParishListAsync(MissionParishQueryDTO query);

        /// <summary>
        /// Returns one mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The mission parish edit form.
        /// Request Flow: MissionParishController.GetMissionParish() -> IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A mission parish of another diocese, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishByIdAsync().
        /// Response Details: ResultArgs with a MissionParishResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs containing the mission parish.</returns>
        Task<ResultArgs> GetMissionParishByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the mission parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish, country and state lists and tell the form whether the Id is typed.
        /// Request Flow: MissionParishController.GetMissionParishOptions() -> IMissionParishService.GetMissionParishOptionsAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: None besides wrapping the lists.
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishOptionsAsync().
        /// Response Details: ResultArgs with a MissionParishOptionsResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetMissionParishOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: MissionParishController.SaveMissionParish() -> IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Duplicates are Conflict; a missing code, an invalid parish or state is UnprocessableEntity.
        /// Repository Interaction: Calls IMissionParishRepository.AddMissionParishAsync().
        /// Response Details: ResultArgs with Created and the new id, UnAuthorized, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new mission parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddMissionParishAsync(MissionParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: MissionParishController.UpdateMissionParish() -> IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: MissionParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, plus NotFound for a mission parish outside the diocese.
        /// Repository Interaction: Calls IMissionParishRepository.UpdateMissionParishAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMissionParishAsync(MissionParishUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: MissionParishController.DeleteMissionParish() -> IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A mission parish outside the diocese answers NotFound.
        /// Repository Interaction: Calls IMissionParishRepository.DeleteMissionParishAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMissionParishAsync(int id);

        #endregion DELETE Methods
    }
}
