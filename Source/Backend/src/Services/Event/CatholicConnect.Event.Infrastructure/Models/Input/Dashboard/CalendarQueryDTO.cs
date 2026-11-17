namespace CatholicConnect.Event.Infrastructure.Models.Input.Dashboard
{
    /// <summary>
    /// Input DTO of the events calendar: the window of dates the page shows (a month plus the neighbouring weeks) and an optional event type.
    /// </summary>
    public class CalendarQueryDTO
    {
        /// <summary>
        /// Gets or sets the first date of the window (inclusive).
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Gets or sets the last date of the window (inclusive).
        /// </summary>
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Gets or sets the event type the calendar is limited to, or null for every type.
        /// </summary>
        public int? EventTypeId { get; set; }
    }
}
