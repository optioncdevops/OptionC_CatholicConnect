namespace CatholicConnect.Event.Infrastructure.Models.Output.Checklist
{
    /// <summary>
    /// One task of the checklist of an event.
    /// </summary>
    public class ChecklistTaskResult
    {
        /// <summary>
        /// Gets or sets the task identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the task name.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the due date, or null.
        /// </summary>
        public DateTime? DueDate { get; set; }

        /// <summary>
        /// Gets or sets the task category identifier, or null.
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the task category name, or null.
        /// </summary>
        public string? CategoryName { get; set; }

        /// <summary>
        /// Gets or sets the assigned contact identifier, or null.
        /// </summary>
        public int? AssignedContactId { get; set; }

        /// <summary>
        /// Gets or sets the assigned user (event staff) identifier, or null.
        /// </summary>
        public int? AssignedUserId { get; set; }

        /// <summary>
        /// Gets or sets the name of the assigned contact, else of the assigned user, or null.
        /// </summary>
        public string? AssignedName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the task is completed.
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets when the task was completed (UTC), or null.
        /// </summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the task is marked important.
        /// </summary>
        public bool IsImportant { get; set; }

        /// <summary>
        /// Gets or sets the status of the task: 0 Not Started, 1 In Progress, 2 On Hold (Completed is the IsCompleted flag, not a status).
        /// </summary>
        public int TaskStatus { get; set; }

        /// <summary>
        /// Gets or sets the place of a pending task in the order.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who created the task, or null.
        /// </summary>
        public string? CreatedByName { get; set; }

        /// <summary>
        /// Gets or sets when the task was created (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The columns of the checklist header: the event, its switch and its last day.
    /// </summary>
    public class ChecklistHeaderResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Checklist module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the first day of the event in its time zone (the earliest due date).
        /// </summary>
        public DateTime EventStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the event in its time zone (the latest due date).
        /// </summary>
        public DateTime EventEndDate { get; set; }
    }

    /// <summary>
    /// The whole checklist of an event (at most 500 tasks: the pending ones in their order, then the completed ones newest first) with the counts.
    /// </summary>
    public class ChecklistListResult: ChecklistHeaderResult
    {
        /// <summary>
        /// Gets or sets the number of pending tasks.
        /// </summary>
        public int PendingCount { get; set; }

        /// <summary>
        /// Gets or sets the number of completed tasks.
        /// </summary>
        public int CompletedCount { get; set; }

        /// <summary>
        /// Gets or sets the tasks.
        /// </summary>
        public List<ChecklistTaskResult> Items { get; set; } = [];
    }

    /// <summary>
    /// The task form: the header, the task (null for the blank add form), the task categories and the active users of the parish.
    /// </summary>
    public class ChecklistFormResult: ChecklistHeaderResult
    {
        /// <summary>
        /// Gets or sets the task, or null for the blank add form.
        /// </summary>
        public ChecklistTaskResult? Task { get; set; }

        /// <summary>
        /// Gets or sets the task categories (support data node 7) of the parish.
        /// </summary>
        public List<EventLookupResult> Categories { get; set; } = [];

        /// <summary>
        /// Gets or sets the contacts of the event the task can be assigned to (at most 500).
        /// </summary>
        public List<EventLookupResult> Contacts { get; set; } = [];

        /// <summary>
        /// Gets or sets the users of the organization (event staff, and the user a task already holds) the task can be assigned to (at most 500).
        /// </summary>
        public List<EventLookupResult> Users { get; set; } = [];
    }
}
