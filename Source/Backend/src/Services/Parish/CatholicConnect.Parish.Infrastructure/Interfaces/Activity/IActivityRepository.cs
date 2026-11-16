namespace CatholicConnect.Parish.Infrastructure.Interfaces.Activity
{
    /// <summary>
    /// Data access of the activities (Parish.usp_Activity_Manage) for the signed-in user's parish; every call names the parent kind the controller fixes.
    /// </summary>
    public interface IActivityRepository
    {
        /// <summary>Reads one page of the activities of one parent.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The parent, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ActivityListResult>> GetListAsync(ActivityParentKind kind, ActivityQueryDTO query);

        /// <summary>Reads one activity with its organisers.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The activity, or null.</returns>
        Task<ActivityResult?> GetByIdAsync(ActivityParentKind kind, int id);

        /// <summary>Reads the parent and the Headed By choices of the form.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The parent (ignored for the church).</param>
        /// <returns>The parent and the choices.</returns>
        Task<ActivityOptionsResult> GetOptionsAsync(ActivityParentKind kind, int? parentId);

        /// <summary>Reads the activities of every kind in a date range.</summary>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The activities by start.</returns>
        Task<List<ActivityCalendarResult>> GetCalendarAsync(ActivityCalendarQueryDTO query);

        /// <summary>Adds an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the parent.</param>
        /// <returns>The outcome.</returns>
        Task<ActivitySaveResult> AddAsync(ActivityParentKind kind, ActivityDTO input);

        /// <summary>Updates an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ActivitySaveResult> UpdateAsync(ActivityParentKind kind, ActivityUpdateDTO input);

        /// <summary>Deletes (soft delete) an activity.</summary>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ActivitySaveResult> DeleteAsync(ActivityParentKind kind, int id);
    }
}
