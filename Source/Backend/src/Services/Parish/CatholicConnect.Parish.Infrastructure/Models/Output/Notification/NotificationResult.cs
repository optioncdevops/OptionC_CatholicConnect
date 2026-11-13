namespace CatholicConnect.Parish.Infrastructure.Models.Output.Notification
{
    /// <summary>
    /// One notification of the signed-in user (Parish.usp_Notification_Manage ActionIds 3 and 4).
    /// </summary>
    public class NotificationResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the plain-text content, or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the route of the app the notification points to, or null.</summary>
        public string? LinkPath { get; set; }

        /// <summary>Gets or sets when the notification was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets when the notification was read (UTC), or null while unread.</summary>
        public DateTime? ReadAt { get; set; }

        /// <summary>Gets or sets the name of the sender, or null.</summary>
        public string? FromName { get; set; }
    }

    /// <summary>
    /// The bell of the header: the number of unread notifications and the five newest of them (ActionId 3).
    /// </summary>
    public class NotificationSummaryResult
    {
        /// <summary>Gets or sets the number of unread notifications.</summary>
        public int UnreadCount { get; set; }

        /// <summary>Gets or sets the five newest unread notifications.</summary>
        public IReadOnlyList<NotificationResult> Latest { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the mark and delete actions: the number of rows changed.
    /// </summary>
    public class NotificationSaveResult
    {
        /// <summary>Gets or sets the number of rows changed.</summary>
        public int Result { get; set; }
    }
}
