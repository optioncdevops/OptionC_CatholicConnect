namespace CatholicConnect.Event.Infrastructure.Models.Input.LiveStream
{
    /// <summary>
    /// Input DTO of a live stream (add and edit; link-only, decision EV7). The times are local to the event's time zone, as on the event form.
    /// </summary>
    public class LiveStreamDTO
    {
        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the join link (an absolute https address).
        /// </summary>
        public string JoinUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the meeting id, or null.
        /// </summary>
        public string? MeetingId { get; set; }

        /// <summary>
        /// Gets or sets the meeting passcode the attendees need, or null.
        /// </summary>
        public string? Passcode { get; set; }

        /// <summary>
        /// Gets or sets the start date (yyyy-MM-dd).
        /// </summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start time (HH:mm).
        /// </summary>
        public string StartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end date (yyyy-MM-dd).
        /// </summary>
        public string EndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end time (HH:mm).
        /// </summary>
        public string EndTime { get; set; } = string.Empty;
    }
}
