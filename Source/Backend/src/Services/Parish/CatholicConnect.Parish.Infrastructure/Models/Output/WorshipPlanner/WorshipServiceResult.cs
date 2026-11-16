namespace CatholicConnect.Parish.Infrastructure.Models.Output.WorshipPlanner
{
    /// <summary>
    /// One row of the worship services or templates list (Parish.usp_WorshipService_Manage ActionId 5).
    /// </summary>
    public class WorshipServiceListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the service.</summary>
        public DateTime ServiceDate { get; set; }

        /// <summary>Gets or sets the start time.</summary>
        public TimeSpan StartsAt { get; set; }

        /// <summary>Gets or sets the end time.</summary>
        public TimeSpan EndsAt { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the service is a template.</summary>
        public bool IsTemplate { get; set; }

        /// <summary>Gets or sets when the service became a template (UTC), or null.</summary>
        public DateTime? TemplatedAt { get; set; }
    }

    /// <summary>
    /// One worship service for the form (Parish.usp_WorshipService_Manage ActionId 4): the list columns and the schedule memo.
    /// </summary>
    public class WorshipServiceResult: WorshipServiceListResult
    {
        /// <summary>Gets or sets the schedule memo, or null.</summary>
        public string? ScheduleMemo { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update, delete, clone and remove actions of the worship planner procedures (Parish.usp_WorshipSetting_Manage,
    /// Parish.usp_WorshipService_Manage, Parish.usp_WorshipServiceItem_Manage, Parish.usp_Rehearsal_Manage, Parish.usp_WorshipTeam_Manage,
    /// Parish.usp_WorshipRole_Manage).
    /// </summary>
    public class WorshipPlannerSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add or a clone (positive), 1 after an update or delete, or a WorshipPlannerSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the worship planner procedures.
    /// </summary>
    public enum WorshipPlannerSaveStatus
    {
        /// <summary>The name exists in its scope (the service title, the team name, the role name, the order number of an item).</summary>
        Exists = -99,

        /// <summary>Another live service of the parish starts at the same date and time.</summary>
        StartTaken = -98,

        /// <summary>A song is not a live song of the parish.</summary>
        SongInvalid = -7,

        /// <summary>A role is not a live worship role of the parish.</summary>
        RoleInvalid = -6,

        /// <summary>A referenced row is not valid (the team of an item, the item of a rehearsal, a member of a team).</summary>
        ReferenceInvalid = -5,

        /// <summary>The row is in use (an item by a rehearsal, a team by an item, a role by a team).</summary>
        InUse = -4,

        /// <summary>Not found (the row, its service or the parish is not live, or is of another parish or scope).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
