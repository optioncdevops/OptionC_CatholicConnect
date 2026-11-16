namespace CatholicConnect.Parish.Application.Contracts.Activity
{
    /// <summary>
    /// Business logic of the activities of the church, the ministries, the base communities and the programs; every call names the parent kind the controller fixes.
    /// </summary>
    public interface IActivityService
    {
        /// <summary>Returns one page of the activities of one parent.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The parent, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetActivitiesAsync(ActivityParentKind kind, ActivityQueryDTO query);

        /// <summary>Returns one activity with its organisers.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs containing the activity.</returns>
        Task<ResultArgs> GetActivityAsync(ActivityParentKind kind, int id);

        /// <summary>Returns the parent and the Headed By choices of the form.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The parent (ignored for the church).</param>
        /// <returns>ResultArgs containing the parent and the choices.</returns>
        Task<ResultArgs> GetOptionsAsync(ActivityParentKind kind, int? parentId);

        /// <summary>Returns the activities of every kind in a date range.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the activities.</returns>
        Task<ResultArgs> GetCalendarAsync(ActivityCalendarQueryDTO query);

        /// <summary>Adds an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the parent.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddActivityAsync(ActivityParentKind kind, ActivityDTO input);

        /// <summary>Updates an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateActivityAsync(ActivityParentKind kind, ActivityUpdateDTO input);

        /// <summary>Deletes an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteActivityAsync(ActivityParentKind kind, int id);
    }
}
