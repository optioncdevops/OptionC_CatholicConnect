namespace CatholicConnect.Parish.Infrastructure.Models.Output.WorshipPlanner
{
    /// <summary>
    /// The columns of a rehearsal the list and the form share.
    /// </summary>
    public class RehearsalBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the schedule item rehearsed.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the rehearsal.</summary>
        public DateTime RehearsalDate { get; set; }

        /// <summary>Gets or sets the start time, or null.</summary>
        public TimeSpan? StartsAt { get; set; }

        /// <summary>Gets or sets the end time, or null.</summary>
        public TimeSpan? EndsAt { get; set; }

        /// <summary>Gets or sets the status (1 Not Started, 2 In Progress, 3 Completed, 4 Cancelled).</summary>
        public byte StatusId { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One row of the rehearsals of a service (Parish.usp_Rehearsal_Manage ActionId 5): the shared columns and the title of the schedule item.
    /// </summary>
    public class RehearsalListResult: RehearsalBaseResult
    {
        /// <summary>Gets or sets the title of the schedule item.</summary>
        public string ItemTitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// One rehearsal for the form (Parish.usp_Rehearsal_Manage ActionId 4): the shared columns and the service.
    /// </summary>
    public class RehearsalResult: RehearsalBaseResult
    {
        /// <summary>Gets or sets the worship service of the rehearsal.</summary>
        public int ServiceId { get; set; }
    }

    /// <summary>
    /// One schedule item of the Schedule select of the rehearsal form (Parish.usp_Rehearsal_Manage ActionId 6).
    /// </summary>
    public class WorshipItemOptionResult
    {
        /// <summary>Gets or sets the identifier of the schedule item.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the order number (smallint).</summary>
        public int OrderNo { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;
    }
}
