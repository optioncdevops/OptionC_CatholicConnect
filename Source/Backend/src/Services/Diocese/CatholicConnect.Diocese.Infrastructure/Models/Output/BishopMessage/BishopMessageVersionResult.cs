namespace CatholicConnect.Diocese.Infrastructure.Models.Output.BishopMessage
{
    /// <summary>
    /// One row of the version history of the Bishop's message (Diocese.usp_BishopMessage_Manage ActionId 3).
    /// </summary>
    public class BishopMessageVersionRowResult
    {
        /// <summary>
        /// Gets or sets the version number (1, 2, 3 ... for the diocese).
        /// </summary>
        public int VersionNo { get; set; }

        /// <summary>
        /// Gets or sets the UTC date and time the version was saved.
        /// </summary>
        public DateTime UpdatedOn { get; set; }

        /// <summary>
        /// Gets or sets the name of the person who saved, as it was then.
        /// </summary>
        public string UpdatedByName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind of change: 1 Created, 2 Updated, 3 Restored.
        /// </summary>
        public int ChangeType { get; set; }

        /// <summary>
        /// Gets or sets the version this one was restored from, or null.
        /// </summary>
        public int? RestoredFromVersionNo { get; set; }

        /// <summary>
        /// Gets or sets the change summary, or null when there is none.
        /// </summary>
        public string? ChangeSummary { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is the current version.
        /// </summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// One saved version of the Bishop's message with its text (Diocese.usp_BishopMessage_Manage ActionId 4).
    /// </summary>
    public class BishopMessageVersionResult: BishopMessageVersionRowResult
    {
        /// <summary>
        /// Gets or sets the message of the version (sanitised HTML, or plain text saved before rich text).
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the version before this one, or null for version 1.
        /// </summary>
        public int? PreviousVersionNo { get; set; }
    }
}
