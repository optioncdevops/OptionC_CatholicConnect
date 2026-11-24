namespace CatholicConnect.Diocese.Infrastructure.Models.Output.BishopMessage
{
    /// <summary>
    /// The Bishop's message of the diocese (Diocese.usp_BishopMessage_Manage ActionId 1).
    /// </summary>
    public class BishopMessageResult
    {
        /// <summary>
        /// Gets or sets the message (plain text); empty when the diocese has none yet.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of the current version (0 when the message has no history yet).
        /// </summary>
        public int VersionNo { get; set; }

        /// <summary>
        /// Gets or sets the UTC date and time of the current version, or null when there is none.
        /// </summary>
        public DateTime? UpdatedOn { get; set; }

        /// <summary>
        /// Gets or sets the name of the person who saved the current version.
        /// </summary>
        public string? UpdatedByName { get; set; }

        /// <summary>
        /// Gets or sets the IANA time zone of the diocese, or null when none is configured yet (filled by the service, not by the procedure).
        /// </summary>
        public string? TimeZoneId { get; set; }
    }
}
