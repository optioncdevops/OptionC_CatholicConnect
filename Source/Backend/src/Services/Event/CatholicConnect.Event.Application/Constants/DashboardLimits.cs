namespace CatholicConnect.Event.Application.Constants
{
    /// <summary>
    /// Limits of the dashboard and calendar requests, shared by the validator and the tests.
    /// </summary>
    public static class DashboardLimits
    {
        /// <summary>The longest calendar window, in days (a month view with its neighbouring weeks is 42).</summary>
        public const int CalendarMaxDays = 62;

        /// <summary>The earliest year the dashboard month filter accepts.</summary>
        public const int YearMin = 2000;

        /// <summary>The latest year the dashboard month filter accepts.</summary>
        public const int YearMax = 2100;

        /// <summary>The first month of the dashboard month filter.</summary>
        public const int MonthMin = 1;

        /// <summary>The last month of the dashboard month filter.</summary>
        public const int MonthMax = 12;
    }
}
