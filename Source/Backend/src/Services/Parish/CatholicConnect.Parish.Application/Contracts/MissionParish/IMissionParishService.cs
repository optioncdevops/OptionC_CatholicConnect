namespace CatholicConnect.Parish.Application.Contracts.MissionParish
{
    /// <summary>
    /// Service contract for the Mission Parishes screens of the Parish microservice (the mission parishes of the signed-in user's parish). Acts as the
    /// business-logic layer between MissionParishController and IMissionParishRepository.
    /// Responsibility:
    /// - Declares the list, read, options, add, update and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IMissionParishService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the mission parishes of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search and sort).
        /// Request Flow: MissionParishController.GetMissionParishes() -> IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync().
        /// Validation Details: MissionParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMissionParishListAsync(MissionParishQueryDTO query);

        /// <summary>
        /// Returns one mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: MissionParishController.GetMissionParish() -> IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A mission parish of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMissionParishRepository.GetMissionParishByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs containing the mission parish.</returns>
        Task<ResultArgs> GetMissionParishByIdAsync(int id);

        /// <summary>
        /// Returns the lists and the code setting of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects and decide whether the Id field is shown.
        /// Request Flow: MissionParishController.GetOptions() -> IMissionParishService.GetOptionsAsync() -> IMissionParishRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IMissionParishRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: MissionParishController.SaveMissionParish() -> IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync().
        /// Validation Details: MissionParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a code or e-mail in use, UnprocessableEntity for a missing code, the parish or the state.
        /// Repository Interaction: Calls IMissionParishRepository.AddMissionParishAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddMissionParishAsync(MissionParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: MissionParishController.UpdateMissionParish() -> IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync().
        /// Validation Details: MissionParishUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict for an e-mail in use, UnprocessableEntity for the state.
        /// Repository Interaction: Calls IMissionParishRepository.UpdateMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMissionParishAsync(MissionParishUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: MissionParishController.DeleteMissionParish() -> IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Conflict while users are attached.
        /// Repository Interaction: Calls IMissionParishRepository.DeleteMissionParishAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMissionParishAsync(int id);

        #endregion DELETE Methods
    }
}
