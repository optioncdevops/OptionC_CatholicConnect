namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Activity
{
    /// <summary>
    /// Repository interface for the activities of the Diocese microservice (the Activities tab of every ministry and of a program).
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Activity_Manage calls used by ActivityService; the owner kind is the controller's, the diocese and the user come from UserContextData.
    /// </summary>
    public interface IActivityRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the activities of one ministry or program.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Activities tab.
        /// Request Flow: IActivityService.GetActivityListAsync() -> IActivityRepository.GetActivityListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the owner kind, the owner and the paging, search and sort values; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ActivitySummaryResult (empty when the owner is not a live one of the diocese and kind).
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="query">The owner and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ActivitySummaryResult>> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query);

        /// <summary>
        /// Reads one activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activity form.
        /// Request Flow: IActivityService.GetActivityByIdAsync() -> IActivityRepository.GetActivityByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind and UserContextData.DioceseId, so an activity of another diocese or owner kind is not found.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync (the activity, then its organizers).
        /// Response Details: The activity with its organizers, or null.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity or null.</returns>
        Task<ActivityResult?> GetActivityByIdAsync(ActivityOwnerKind kind, int id);

        /// <summary>
        /// Reads the owner and the people that may head an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Headed By list and the date limits of the activity form.
        /// Request Flow: IActivityService.GetActivityOptionsAsync() -> IActivityRepository.GetActivityOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the owner kind, the owner, the search prefix and the number of rows.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The owner (null when not found) and the people.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="query">The owner, the search prefix and the number of rows.</param>
        /// <returns>The owner and the people.</returns>
        Task<ActivityOptionsResult> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity with its organizers, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IActivityService.AddActivityAsync() -> IActivityRepository.AddActivityAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the organizers as one JSON array, UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or a negative code.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="input">The values of the new activity.</param>
        /// <returns>The new id or a negative code.</returns>
        Task<int> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity and replaces its organizers, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateActivityAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the owner is the row's own.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The outcome code.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        Task<ActivitySaveStatus> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Activities tab.
        /// Request Flow: IActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteActivityAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the owner kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ActivityManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or OwnerInactive.
        /// </remarks>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ActivitySaveStatus> DeleteActivityAsync(ActivityOwnerKind kind, int id);

        #endregion DELETE Methods
    }
}
