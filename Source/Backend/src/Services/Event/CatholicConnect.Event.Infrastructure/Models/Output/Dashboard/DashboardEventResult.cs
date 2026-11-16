namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one upcoming event of the dashboard.
    /// </summary>
    public class DashboardEventResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the event name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the event in the time zone of the event.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end of the event in the time zone of the event.
        /// </summary>
        public DateTime EndsAt { get; set; }

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of attendees of the event.
        /// </summary>
        public int AttendeeCount { get; set; }
    }
}
