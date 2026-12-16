namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AISecurity
{
    /// <summary>
    /// One row of the blocked request list: who, which diocese or parish, when, the category and an excerpt of the message. Mapped by Dapper from AIAssistant.usp_SecurityEvent_Manage (ActionId 2).
    /// </summary>
    public class AISecurityEventListResult
    {
        /// <summary>Gets or sets the security event identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets when the request was blocked (UTC).</summary>
        public DateTime OccurredAt { get; set; }

        /// <summary>Gets or sets the portal of the user, diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind of organization of the user: 1 diocese, 2 parish.</summary>
        public int TenantType { get; set; }

        /// <summary>Gets or sets the name of the user's organization (the diocese or the parish); null when it is no longer found.</summary>
        public string? TenantName { get; set; }

        /// <summary>Gets or sets the name of the diocese; null when it is no longer found.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the name of the parish; null for a diocese user.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the user who wrote the message.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name of the user; null when the user is no longer found.</summary>
        public string? UserName { get; set; }

        /// <summary>Gets or sets the e-mail of the user; null when the user is no longer found.</summary>
        public string? UserEmail { get; set; }

        /// <summary>Gets or sets the role name of the user; null when unknown.</summary>
        public string? RoleName { get; set; }

        /// <summary>Gets or sets the category (1 Database, 2 User Security, 3 System Configuration, 4 Other Organization Data, 5 Assistant Rules, 6 AI Specific, 7 Financial, 8 Harmful Request, 9 Application Changes, 10 People Data).</summary>
        public int Category { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the severity (1 Low, 2 Medium, 3 High).</summary>
        public int Severity { get; set; }

        /// <summary>Gets or sets the severity name.</summary>
        public string SeverityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first part of the message (at most 300 characters); empty when the message held a secret.</summary>
        public string MessageExcerpt { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether staff reviewed the event.</summary>
        public bool IsReviewed { get; set; }

        /// <summary>Gets or sets the name of the staff user who last reviewed or reopened it; null when never.</summary>
        public string? ReviewedByName { get; set; }

        /// <summary>Gets or sets when it was last reviewed or reopened (UTC); null when never.</summary>
        public DateTime? ReviewedAt { get; set; }

        /// <summary>Gets or sets the note of the last review; null when none.</summary>
        public string? ReviewNote { get; set; }
    }

    /// <summary>
    /// The totals of the summary above the list. Mapped by Dapper from AIAssistant.usp_SecurityEvent_Manage (ActionId 3, first result set).
    /// </summary>
    public class AISecurityTotalsResult
    {
        /// <summary>Gets or sets the number of events in the range.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the number of events not reviewed yet.</summary>
        public int Unreviewed { get; set; }

        /// <summary>Gets or sets the number of High severity events.</summary>
        public int High { get; set; }

        /// <summary>Gets or sets the number of Medium severity events.</summary>
        public int Medium { get; set; }

        /// <summary>Gets or sets the number of Low severity events.</summary>
        public int Low { get; set; }
    }

    /// <summary>
    /// The number of events of one category. Mapped by Dapper from AIAssistant.usp_SecurityEvent_Manage (ActionId 3, second result set).
    /// </summary>
    public class AISecurityCategoryCountResult
    {
        /// <summary>Gets or sets the category (1 to 10).</summary>
        public int Category { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of events of the category.</summary>
        public int Count { get; set; }
    }

    /// <summary>
    /// A user with blocked requests. Mapped by Dapper from AIAssistant.usp_SecurityEvent_Manage (ActionId 3, third result set).
    /// </summary>
    public class AISecurityTopUserResult
    {
        /// <summary>Gets or sets the user.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name of the user; null when the user is no longer found.</summary>
        public string? UserName { get; set; }

        /// <summary>Gets or sets the organization of the user's latest attempt; null when it is no longer found.</summary>
        public string? TenantName { get; set; }

        /// <summary>Gets or sets the number of blocked requests of the user in the range.</summary>
        public int Attempts { get; set; }

        /// <summary>Gets or sets the time of the latest attempt (UTC).</summary>
        public DateTime LastAt { get; set; }
    }

    /// <summary>
    /// The summary of the blocked requests: the totals, the categories that occur (most events first) and the ten users with most attempts.
    /// </summary>
    public class AISecuritySummaryResult: AISecurityTotalsResult
    {
        /// <summary>Gets or sets the categories that occur in the range, most events first.</summary>
        public List<AISecurityCategoryCountResult> ByCategory { get; set; } = [];

        /// <summary>Gets or sets the ten users with most blocked requests in the range.</summary>
        public List<AISecurityTopUserResult> TopUsers { get; set; } = [];
    }

    /// <summary>
    /// The row that recorded a security event (usp_SecurityEvent_Manage ActionId 1).
    /// </summary>
    public class AISecurityEventAddResult
    {
        /// <summary>Gets or sets the new event identifier, or 0 when the same user sent the same blocked message within a minute and no second row was written.</summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// The counts of one purge of security events. Mapped by Dapper from AIAssistant.usp_Retention_Manage (ActionId 7). Counts only.
    /// </summary>
    public class AISecurityEventRetentionResult
    {
        /// <summary>Gets or sets the number of security events deleted (older than the period).</summary>
        public long RowsDeleted { get; set; }

        /// <summary>Gets or sets the period in days that was applied (the setting SecurityEventRetentionDays clamped to 30 to 3650).</summary>
        public int RetentionDays { get; set; }
    }
}
