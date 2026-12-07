namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the checklist (decisions P7-7 and P7-8), shared by the validators and the repository; they equal the column sizes of script 099.
    /// </summary>
    public static class ChecklistLimits
    {
        /// <summary>The longest task name (Event.ChecklistTask.Title).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The most tasks of an event (the list is returned whole).</summary>
        public const int TasksMax = 500;

        /// <summary>The highest task status: 0 Not Started, 1 In Progress, 2 On Hold (Event.ChecklistTask.TaskStatus).</summary>
        public const int TaskStatusMax = 2;
    }
}
