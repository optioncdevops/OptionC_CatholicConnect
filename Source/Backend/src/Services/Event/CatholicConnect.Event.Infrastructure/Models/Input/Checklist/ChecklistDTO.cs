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
        /// Gets or sets the active user of the parish the task is assigned to, or null.
        /// </summary>
        public int? AssignedUserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the task is completed.
        /// </summary>
        public bool IsCompleted { get; set; }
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
