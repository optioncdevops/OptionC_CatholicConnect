namespace CatholicConnect.Diocese.Application.Contracts.DioceseLeadership
{
    /// <summary>
    /// Service contract for the leadership history (Bishop, Bishop's Secretary, Vicar General, Administrator) of the signed-in user's diocese.
    /// Acts as the business-logic layer between DioceseLeadershipController and IDioceseLeadershipRepository.
    /// </summary>
    public interface IDioceseLeadershipService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole leadership history of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the leadership history of the Diocese Details page.
        /// Request Flow: DioceseLeadershipController.GetDioceseLeadership() -> IDioceseLeadershipService.GetDioceseLeadershipAsync() -> IDioceseLeadershipRepository.GetDioceseLeadershipAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The diocese is the user's own; the list is bounded and returned whole.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.GetDioceseLeadershipAsync().
        /// Response Details: ResultArgs with a list of DioceseLeadershipResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the history rows.</returns>
        Task<ResultArgs> GetDioceseLeadershipAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a past holder of an office to the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the leadership history.
        /// Request Flow: DioceseLeadershipController.SaveDioceseLeadership() -> IDioceseLeadershipService.AddDioceseLeadershipAsync() -> IDioceseLeadershipRepository.AddDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A period that ends before it starts is UnprocessableEntity; a period that overlaps another holder of the same office is Conflict.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.AddDioceseLeadershipAsync().
        /// Response Details: ResultArgs with Created and the new id, UnAuthorized, UnprocessableEntity, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The office and the values of the past holder.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddDioceseLeadershipAsync(DioceseLeadershipDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a history row.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the leadership history.
        /// Request Flow: DioceseLeadershipController.UpdateDioceseLeadership() -> IDioceseLeadershipService.UpdateDioceseLeadershipAsync() -> IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, plus NotFound for a row outside the diocese and UnprocessableEntity when the current holder is given an end date.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, UnprocessableEntity, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a past history row (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the leadership history.
        /// Request Flow: DioceseLeadershipController.DeleteDioceseLeadership() -> IDioceseLeadershipService.DeleteDioceseLeadershipAsync() -> IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A row outside the diocese answers NotFound; the current holder cannot be deleted (UnprocessableEntity).
        /// Repository Interaction: Calls IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="id">The history row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDioceseLeadershipAsync(int id);

        #endregion DELETE Methods
    }
}
