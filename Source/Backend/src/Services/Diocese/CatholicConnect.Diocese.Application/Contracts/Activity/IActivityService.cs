namespace CatholicConnect.Diocese.Application.Contracts.Activity
{
    /// <summary>
    /// Service contract for the activities of the ministries and programs of the signed-in user's diocese.
    /// Acts as the business-logic layer between the activity controllers (one per owner kind, each guarded by the owner's own feature) and IActivityRepository.
    /// </summary>
    public interface IActivityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the activities of one ministry or program.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities tab list (paged, sorted and searched on the server).
        /// Request Flow: Activity controller GetActivities() -> IActivityService.GetActivityListAsync() -> IActivityRepository.GetActivityListAsync().
        /// Validation Details: ActivityQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An owner of another diocese or kind gives an empty page.
        /// Repository Interaction: Calls IActivityRepository.GetActivityListAsync().
        /// Response Details: ResultArgs with a PagedResult of ActivitySummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="query">The owner and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query);

        /// <summary>
        /// Returns one activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activity form.
        /// Request Flow: Activity controller GetActivity() -> IActivityService.GetActivityByIdAsync() -> IActivityRepository.GetActivityByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An activity of another diocese or owner kind answers NotFound.
        /// Repository Interaction: Calls IActivityRepository.GetActivityByIdAsync().
        /// Response Details: ResultArgs with an ActivityResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs containing the activity.</returns>
        Task<ResultArgs> GetActivityByIdAsync(ActivityOwnerKind kind, int id);

        /// <summary>
        /// Returns the owner and the people that may head an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Headed By list and the date limits of the activity form.
        /// Request Flow: Activity controller GetActivityOptions() -> IActivityService.GetActivityOptionsAsync() -> IActivityRepository.GetActivityOptionsAsync().
        /// Validation Details: ActivityPersonQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An owner that is not a live one of the diocese and kind answers NotFound.
        /// Repository Interaction: Calls IActivityRepository.GetActivityOptionsAsync().
        /// Response Details: ResultArgs with an ActivityOptionsResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="query">The owner, the search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Activity controller SaveActivity() -> IActivityService.AddActivityAsync() -> IActivityRepository.AddActivityAsync().
        /// Validation Details: ActivityDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created); a refusal is mapped by ActivityStatusMap.
        /// Repository Interaction: Calls IActivityRepository.AddActivityAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="input">The values of the new activity.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity and replaces its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Activity controller UpdateActivity() -> IActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateActivityAsync().
        /// Validation Details: ActivityUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; a refusal is mapped by ActivityStatusMap.
        /// Repository Interaction: Calls IActivityRepository.UpdateActivityAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Activities tab.
        /// Request Flow: Activity controller DeleteActivity() -> IActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteActivityAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; an inactive owner answers UnprocessableEntity.
        /// Repository Interaction: Calls IActivityRepository.DeleteActivityAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteActivityAsync(ActivityOwnerKind kind, int id);

        #endregion DELETE Methods
    }
}
