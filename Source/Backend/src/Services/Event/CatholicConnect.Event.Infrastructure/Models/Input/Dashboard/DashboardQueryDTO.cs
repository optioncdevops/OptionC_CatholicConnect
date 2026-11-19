namespace CatholicConnect.Event.Infrastructure.Models.Input.Dashboard
{
    /// <summary>
    /// Input DTO of the dashboard: an optional month filter. Both values give the events that start in that month; neither gives every event.
    /// </summary>
    public class DashboardQueryDTO
    {
        /// <summary>
        /// Gets or sets the year of the month filter, or null for no month filter.
        /// </summary>
        public int? Year { get; set; }

        /// <summary>
        /// Gets or sets the month of the month filter (1 to 12), or null for no month filter.
        /// </summary>
        public int? Month { get; set; }
    }
}
