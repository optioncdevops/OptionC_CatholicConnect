namespace CatholicConnect.Diocese.Infrastructure.Models.Input.BishopMessage
{
    /// <summary>
    /// Query DTO of the version history of the Bishop's message (paging and search come from <see cref="PagedQueryDTO"/>; the list is always newest first).
    /// </summary>
    public class BishopMessageHistoryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the first calendar day of the filter, a day of the diocese's own time zone (the day the grid shows), or null for no lower bound.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last calendar day of the filter (diocese time zone, inclusive), or null for no upper bound.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the IANA time zone of the viewer's browser. Used ONLY while the diocese has no time zone configured (so the filter keeps matching what the grid shows);
        /// ignored once the diocese has one.
        /// </summary>
        public string? TimeZoneId { get; set; }

        /// <summary>
        /// Gets or sets the name of the person who saved, or null for everyone.
        /// </summary>
        public string? UpdatedByName { get; set; }
    }
}
