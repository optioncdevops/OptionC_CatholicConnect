namespace CatholicConnect.Event.Infrastructure.Models.Output.LiveStream
{
    /// <summary>
    /// One live stream of an event (link-only); the times are local to the event's time zone.
    /// </summary>
    public class LiveStreamResult
    {
        /// <summary>
        /// Gets or sets the live stream identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the join link.
        /// </summary>
        public string JoinUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the meeting id, or null.
        /// </summary>
        public string? MeetingId { get; set; }

        /// <summary>
        /// Gets or sets the meeting passcode, or null.
        /// </summary>
        public string? Passcode { get; set; }

        /// <summary>
        /// Gets or sets the start, local to the event.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end, local to the event.
        /// </summary>
        public DateTime EndsAt { get; set; }

        /// <summary>
        /// Gets or sets when the live stream was added (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The live streams of an event (at most 50, by start) with the event header the form needs (online flag, time zone, the event's start and end).
    /// </summary>
    public class LiveStreamListResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the event is online (only an online event can have live streams).
        /// </summary>
        public bool IsOnline { get; set; }

        /// <summary>
        /// Gets or sets the time zone of the event (a name of sys.time_zone_info).
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the event, local.
        /// </summary>
        public DateTime EventStart { get; set; }

        /// <summary>
        /// Gets or sets the end of the event, local.
        /// </summary>
        public DateTime EventEnd { get; set; }

        /// <summary>
        /// Gets or sets the live streams.
        /// </summary>
        public List<LiveStreamResult> Items { get; set; } = [];
    }

    /// <summary>
    /// The live streams of the event of a participant's Confirmed booking (the join links of My Events).
    /// </summary>
    public class ParticipantLiveStreamResult
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event.
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the live streams.
        /// </summary>
        public List<LiveStreamResult> Items { get; set; } = [];
    }
}
