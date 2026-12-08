namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Fixed values of module 1 (Dashboard; script 643): the window of the tasks and the sizes of the lists, passed to Seminary.usp_Dashboard_Manage.
    /// </summary>
    public static class DashboardLimits
    {
        /// <summary>The days of "the next / more than N days" of the tasks.</summary>
        public const int WindowDays = 30;

        /// <summary>The rows of each task list.</summary>
        public const int TaskListSize = 5;

        /// <summary>The rows of the staff and the recent activity.</summary>
        public const int TopRows = 10;
    }
}
