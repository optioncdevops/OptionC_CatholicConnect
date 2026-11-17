namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// Limits of the dashboard and calendar requests, shared by the validator and the tests.
    /// </summary>
    public static class DashboardLimits
    {
        /// <summary>The longest calendar window, in days (a month view with its neighbouring weeks is 42).</summary>
        public const int CalendarMaxDays = 62;
    }
}
