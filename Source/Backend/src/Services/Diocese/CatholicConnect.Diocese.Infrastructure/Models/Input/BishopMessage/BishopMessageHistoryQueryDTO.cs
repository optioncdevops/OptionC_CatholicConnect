namespace CatholicConnect.Diocese.Infrastructure.Models.Input.BishopMessage
{
    /// <summary>
    /// Query DTO of the version history of the Bishop's message (paging and search come from <see cref="PagedQueryDTO"/>; the list is always newest first).
    /// </summary>
    public class BishopMessageHistoryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the first calendar day of the filter (UTC), or null for no lower bound.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last calendar day of the filter (UTC), or null for no upper bound.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the name of the person who saved, or null for everyone.
        /// </summary>
        public string? UpdatedByName { get; set; }
    }
}
