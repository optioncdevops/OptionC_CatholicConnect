namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a livestream event of the parish (staff, Prayer Content).
    /// </summary>
    public class LivestreamEventBaseDTO
    {
        /// <summary>Gets or sets the title of the broadcast.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the presider, empty when none.</summary>
        public string? Presider { get; set; }

        /// <summary>Gets or sets the start of the broadcast (UTC).</summary>
        public DateTime? StartsAt { get; set; }

        /// <summary>Gets or sets the end of the broadcast (UTC).</summary>
        public DateTime? EndsAt { get; set; }

        /// <summary>Gets or sets the schedule text of the upcoming list, for example "Every Sunday · 10:30 AM CT".</summary>
        public string? WhenText { get; set; }

        /// <summary>Gets or sets the tag of the upcoming list.</summary>
        public string? Tag { get; set; }

        /// <summary>Gets or sets the address of the live stream.</summary>
        public string? StreamUrl { get; set; }

        /// <summary>Gets or sets the address of the replay.</summary>
        public string? ReplayUrl { get; set; }
    }

    /// <summary>
    /// Input of a livestream event save: 0 adds, above 0 changes.
    /// </summary>
    public class LivestreamEventDTO: LivestreamEventBaseDTO
    {
        /// <summary>Gets or sets the event identifier; 0 when an event is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the livestream events list: paging, search on title and presider, sort by startsAt or title.
    /// </summary>
    public class LivestreamEventQueryDTO: PagedQueryDTO
    {
    }
}
