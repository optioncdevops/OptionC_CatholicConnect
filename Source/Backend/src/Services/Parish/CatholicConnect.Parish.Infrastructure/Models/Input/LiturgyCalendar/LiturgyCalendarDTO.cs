namespace CatholicConnect.Parish.Infrastructure.Models.Input.LiturgyCalendar
{
    /// <summary>
    /// Query of the liturgy calendar: the first and the last day (at most MassScheduleLimits.CalendarMaxDays days). Bound from the query string of
    /// LiturgyCalendarController.GetLiturgyCalendar.
    /// </summary>
    public class LiturgyCalendarQueryDTO
    {
        /// <summary>Gets or sets the first day (required).</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day (required, not before the first).</summary>
        public DateTime? ToDate { get; set; }
    }
}
