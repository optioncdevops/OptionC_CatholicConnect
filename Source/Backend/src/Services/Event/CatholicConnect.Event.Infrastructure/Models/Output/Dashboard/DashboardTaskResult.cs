namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one pending checklist task of the dashboard widget.
    /// </summary>
    public class DashboardTaskResult
    {
        /// <summary>
        /// Gets or sets the task identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the event the task belongs to.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event the task belongs to.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the task title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the due date, or null when the task has none.
        /// </summary>
        public DateTime? DueDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the task is marked important.
        /// </summary>
        public bool IsImportant { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the due date is before today.
        /// </summary>
        public bool IsOverdue { get; set; }
    }
}
