namespace CatholicConnect.Event.Infrastructure.Models.Input.Checklist
{
    /// <summary>
    /// Input DTO of a checklist task (add and edit). The completion stamps and the order are set by the server.
    /// </summary>
    public class ChecklistTaskDTO
    {
        /// <summary>
        /// Gets or sets the task name.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the due date (yyyy-MM-dd), or null.
        /// </summary>
        public string? DueDate { get; set; }

        /// <summary>
        /// Gets or sets the task category (a Task Category, support data node 7, of the parish), or null.
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the contact of the event the task is assigned to, or null.
        /// </summary>
        public int? AssignedContactId { get; set; }

        /// <summary>
        /// Gets or sets the user of the organization (event staff) the task is assigned to, or null. At most one of the contact and the user is set.
        /// </summary>
        public int? AssignedUserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the task is completed.
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets the status of the task: 0 Not Started, 1 In Progress, 2 On Hold; null keeps the stored status on an edit (Not Started on an add).
        /// </summary>
        public int? TaskStatus { get; set; }
    }

    /// <summary>
    /// Input DTO of the status of one task (the status dropdown of the grid).
    /// </summary>
    public class ChecklistStatusDTO
    {
        /// <summary>
        /// Gets or sets the status: 0 Not Started, 1 In Progress, 2 On Hold. Completed is not a status: the Done flag sets it.
        /// </summary>
        public int TaskStatus { get; set; }
    }

    /// <summary>
    /// Input DTO of the order of the pending tasks of an event.
    /// </summary>
    public class ChecklistOrderDTO
    {
        /// <summary>
        /// Gets or sets the identifiers of every pending task of the event in the new order (1 to 500, each once).
        /// </summary>
        public List<int> Ids { get; set; } = [];
    }
}
