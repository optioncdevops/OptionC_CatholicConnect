namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AISecurity
{
    /// <summary>
    /// Query DTO of the blocked request list of the AI Security page. Bound from the query string of AISecurityController.GetAISecurityEventList. The search text is contained in the user, organization or message
    /// excerpt. Sort columns: OccurredAt (the default, newest first), Severity, Category, TenantName and UserName. The date range is in whole UTC days, both days included.
    /// </summary>
    public class AISecurityEventQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the range (the time is ignored); null for no lower limit.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day of the range, included (the time is ignored); null for no upper limit.</summary>
        public DateTime? ToDate { get; set; }

        /// <summary>Gets or sets the category filter (1 to 10); null for all.</summary>
        public int? Category { get; set; }

        /// <summary>Gets or sets the severity filter (1 Low, 2 Medium, 3 High); null for all.</summary>
        public int? Severity { get; set; }

        /// <summary>Gets or sets the portal filter, diocese or parish; null for all.</summary>
        public string? Portal { get; set; }

        /// <summary>Gets or sets the review filter: true only the reviewed, false only the unreviewed; null for all.</summary>
        public bool? IsReviewed { get; set; }
    }

    /// <summary>
    /// Query DTO of the summary above the blocked request list. Bound from the query string of AISecurityController.GetAISecuritySummary. The same date range and portal as the list.
    /// </summary>
    public class AISecuritySummaryQueryDTO
    {
        /// <summary>Gets or sets the first day of the range (the time is ignored); null for no lower limit.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day of the range, included (the time is ignored); null for no upper limit.</summary>
        public DateTime? ToDate { get; set; }

        /// <summary>Gets or sets the portal filter, diocese or parish; null for all.</summary>
        public string? Portal { get; set; }
    }

    /// <summary>
    /// Input DTO to mark a blocked request reviewed, or reopen it. Bound from the JSON body of AISecurityController.ReviewAISecurityEvent. The staff user is the signed-in user, never a value of the request.
    /// </summary>
    public class AISecurityReviewDTO
    {
        /// <summary>Gets or sets the security event identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is reviewed (true, the default) or reopened (false).</summary>
        public bool IsReviewed { get; set; } = true;

        /// <summary>Gets or sets the optional note of the reviewer, at most <see cref="AISecurityLimits.NoteMaxLength"/> characters.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Repository input to record one blocked chat request (usp_SecurityEvent_Manage ActionId 1). The values come from the verified token and the access check, never from the request.
    /// </summary>
    public class AISecurityEventAddDTO
    {
        /// <summary>Gets or sets the portal of the chat user, diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese of the user.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the parish of the user; 0 for a diocese-level user.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the AI customer account of the user, or null when none was resolved.</summary>
        public int? AccountId { get; set; }

        /// <summary>Gets or sets the user who wrote the message.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the role of the user, or 0 when unknown.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the category of the event (1 to 10).</summary>
        public int Category { get; set; }

        /// <summary>Gets or sets the severity of the event (1 Low, 2 Medium, 3 High).</summary>
        public int Severity { get; set; }

        /// <summary>Gets or sets the first part of the message, empty when it held a secret.</summary>
        public string MessageExcerpt { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcomes of a review (usp_SecurityEvent_Manage ActionId 4, the RowsAffected of an AIRowsAffectedResult) that the service maps to a status code.
    /// </summary>
    public static class AISecurityOutcome
    {
        /// <summary>The security event does not exist.</summary>
        public const int NotFound = -1;

        /// <summary>Nothing was written because the event already was in that state with the same note.</summary>
        public const int NoChange = 0;
    }

    /// <summary>
    /// The allowed values of the security event lists and the review.
    /// </summary>
    public static class AISecurityLimits
    {
        /// <summary>The sort columns of the blocked request list (the whitelist of usp_SecurityEvent_Manage ActionId 2).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["OccurredAt", "Severity", "Category", "TenantName", "UserName"];

        /// <summary>The portals whose chat users are recorded.</summary>
        public static readonly IReadOnlyCollection<string> Portals = [AIChatLimits.DiocesePortal, AIChatLimits.ParishPortal];

        /// <summary>The most characters of the message excerpt that is kept.</summary>
        public const int ExcerptMaxLength = 300;

        /// <summary>The most characters of a review note.</summary>
        public const int NoteMaxLength = 300;

        /// <summary>The portal code column size.</summary>
        public const int PortalMaxLength = 20;
    }
}
