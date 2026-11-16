namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// The columns every rehearsal save sends (add and update): the schedule item, the title, the date, the start and end times, the status and the description.
    /// </summary>
    public class RehearsalBaseDTO
    {
        /// <summary>Gets or sets the schedule item rehearsed (a live item of the service).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the title (required, at most 100 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the rehearsal (required).</summary>
        public DateTime? RehearsalDate { get; set; }

        /// <summary>Gets or sets the start time, or null.</summary>
        public TimeSpan? StartsAt { get; set; }

        /// <summary>Gets or sets the end time, or null (after the start when both are given).</summary>
        public TimeSpan? EndsAt { get; set; }

        /// <summary>Gets or sets the status (1 Not Started, 2 In Progress, 3 Completed, 4 Cancelled).</summary>
        public byte StatusId { get; set; }

        /// <summary>Gets or sets the description, or null (at most 500 characters).</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO to add a rehearsal to a worship service of the signed-in user's parish. Bound from the JSON body of RehearsalController.SaveRehearsal.
    /// </summary>
    public class RehearsalDTO: RehearsalBaseDTO
    {
        /// <summary>Gets or sets the worship service the rehearsal is added to.</summary>
        public int ServiceId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a rehearsal (the service is the rehearsal's). Bound from the JSON body of RehearsalController.UpdateRehearsal.
    /// </summary>
    public class RehearsalUpdateDTO: RehearsalBaseDTO
    {
        /// <summary>Gets or sets the identifier of the rehearsal to update.</summary>
        public int Id { get; set; }
    }
}
