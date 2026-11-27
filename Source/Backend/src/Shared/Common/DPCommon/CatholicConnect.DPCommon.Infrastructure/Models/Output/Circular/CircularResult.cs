namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.Circular
{
    /// <summary>
    /// The columns every answer of a circular shows (the list row and the detail item of dbo.usp_Circular_Manage ActionIds 5 and 4). The dates are text on the wire: the days
    /// yyyy-MM-dd, PublishAt ISO 8601 UTC ending in Z (the procedure formats them).
    /// </summary>
    public class CircularBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the circular number (typed, or {yyyy}/{NNN} assigned by the server).</summary>
        public string CircularNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the issuer.</summary>
        public string IssuedByName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the language, or null.</summary>
        public string? LanguageName { get; set; }

        /// <summary>Gets or sets the issue date as yyyy-MM-dd.</summary>
        public string IssueDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the effective date as yyyy-MM-dd, or null.</summary>
        public string? EffectiveDate { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Withdrawn.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the publish instant (ISO 8601 UTC, ending in Z).</summary>
        public string PublishAt { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the circular is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether the circular is a diocese circular (read only in the Parish portal).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change the circular (its own scope and Read/Write on the feature).</summary>
        public bool IsEditable { get; set; }

        /// <summary>Gets or sets a value indicating whether a live Published circular supersedes this one.</summary>
        public bool IsSuperseded { get; set; }

        /// <summary>Gets or sets a value indicating whether every target parish must acknowledge the circular.</summary>
        public bool IsAcknowledgmentRequired { get; set; }

        /// <summary>Gets or sets the acknowledgment due date as yyyy-MM-dd, or null.</summary>
        public string? AcknowledgmentDueDate { get; set; }
    }

    /// <summary>
    /// One row of the circular list (dbo.usp_Circular_Manage ActionId 5): the shared columns, the acknowledgment of the caller's parish (Parish portal) and the acknowledgment
    /// counts (Diocese portal, a circular that requires acknowledgment).
    /// </summary>
    public class CircularListResult: CircularBaseResult
    {
        /// <summary>Gets or sets the instant the caller's parish acknowledged the circular (Parish portal; ISO 8601 UTC ending in Z), or null.</summary>
        public string? AcknowledgedAt { get; set; }

        /// <summary>
        /// Gets or sets the acknowledgment state of the caller's parish, computed on the server's UTC day (Parish portal, a diocese circular that requires acknowledgment): 1
        /// Acknowledged, 2 Pending, 3 Overdue (pending after the due date); 0 otherwise (not required, a parish circular, the Diocese portal, or Withdrawn and not acknowledged).
        /// </summary>
        public int AcknowledgmentStatus { get; set; }

        /// <summary>Gets or sets the number of target parishes that acknowledged (Diocese portal, acknowledgment required), or null.</summary>
        public int? AcknowledgedCount { get; set; }

        /// <summary>Gets or sets the number of target parishes (Diocese portal, acknowledgment required), or null.</summary>
        public int? TargetCount { get; set; }
    }

    /// <summary>
    /// The circular of GetCircularById (dbo.usp_Circular_Manage ActionId 4, first result set): the shared columns and every other column of the form and the view.
    /// </summary>
    public class CircularResult: CircularBaseResult
    {
        /// <summary>Gets or sets the parish of a parish circular, or null for a diocese circular.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the issuer.</summary>
        public int IssuedById { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the language, or null.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the short description (plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the content (sanitized rich text), or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the read-out instruction, or null.</summary>
        public string? ReadOutInstruction { get; set; }

        /// <summary>Gets or sets the circular this one supersedes, or null.</summary>
        public int? SupersedesId { get; set; }

        /// <summary>Gets or sets the number of the circular this one supersedes (null when none or deleted).</summary>
        public string? SupersedesNumber { get; set; }

        /// <summary>Gets or sets the live Published circular that supersedes this one, or null.</summary>
        public int? SupersededById { get; set; }

        /// <summary>Gets or sets the number of the circular that supersedes this one, or null.</summary>
        public string? SupersededByNumber { get; set; }

        /// <summary>Gets or sets the expiry instant (ISO 8601 UTC, ending in Z), or null.</summary>
        public string? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese circular reaches every parish.</summary>
        public bool AllParishes { get; set; }

        /// <summary>Gets or sets a value indicating whether the circular file is uploaded.</summary>
        public bool HasFile { get; set; }
    }

    /// <summary>
    /// An identifier and a name: a target parish, an audience role, a language, or a parish or role of the options.
    /// </summary>
    public class CircularLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A category or an issuer of the options: the system rows (offered in every diocese) are read only.
    /// </summary>
    public class CircularOptionResult: CircularLookupResult
    {
        /// <summary>Gets or sets a value indicating whether the row is a system row.</summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// A file of a circular (the bytes are served by GetCircularFile and GetAttachment).
    /// </summary>
    public class CircularFileResult
    {
        /// <summary>Gets or sets the identifier of the file.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 attachment, 2 the circular file.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The acknowledgment of the caller's parish (Parish portal, ActionId 4, fifth result set).
    /// </summary>
    public class CircularParishAcknowledgmentResult
    {
        /// <summary>Gets or sets the acknowledgment instant (ISO 8601 UTC, ending in Z).</summary>
        public string AcknowledgedAt { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the user who acknowledged, or null when the account is gone.</summary>
        public string? AcknowledgedByName { get; set; }
    }

    /// <summary>
    /// The acknowledgment counts of a diocese circular over its target parishes (ActionId 4 sixth result set, ActionId 12 first result set): Total = Acknowledged + Pending +
    /// Overdue.
    /// </summary>
    public class CircularAcknowledgmentSummaryResult
    {
        /// <summary>Gets or sets the number of target parishes.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the number of parishes that acknowledged.</summary>
        public int Acknowledged { get; set; }

        /// <summary>Gets or sets the number of parishes still to acknowledge before the due date.</summary>
        public int Pending { get; set; }

        /// <summary>Gets or sets the number of parishes still to acknowledge after the due date.</summary>
        public int Overdue { get; set; }
    }

    /// <summary>
    /// The answer of GetCircularById: the circular, its target parishes (Diocese portal), its audience roles, its files and the acknowledgment in one call.
    /// </summary>
    public class CircularDetailResult
    {
        /// <summary>Gets or sets the circular.</summary>
        public CircularResult Item { get; set; } = new();

        /// <summary>Gets or sets the target parishes of a diocese circular (empty for all parishes, a parish circular, or a Parish portal caller).</summary>
        public List<CircularLookupResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the audience roles (empty: every user of the scope).</summary>
        public List<CircularLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the files: the circular file (kind 2) first, then the attachments (kind 1).</summary>
        public List<CircularFileResult> Files { get; set; } = [];

        /// <summary>
        /// Gets or sets the acknowledgment: a CircularParishAcknowledgmentResult in the Parish portal (null when the parish has not acknowledged), a
        /// CircularAcknowledgmentSummaryResult for a Diocese portal manager of a circular that requires acknowledgment, otherwise null.
        /// </summary>
        public object? Acknowledgment { get; set; }
    }

    /// <summary>
    /// The answer of GetCircularOptions: the categories, the issuers, the languages, the roles and (Diocese portal) the parishes the form and the filters offer.
    /// </summary>
    public class CircularOptionsResult
    {
        /// <summary>Gets or sets the categories offered to the diocese.</summary>
        public List<CircularOptionResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the issuers offered to the diocese.</summary>
        public List<CircularOptionResult> Issuers { get; set; } = [];

        /// <summary>Gets or sets the active languages.</summary>
        public List<CircularLookupResult> Languages { get; set; } = [];

        /// <summary>Gets or sets the audience roles offered by the portal.</summary>
        public List<CircularLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the live main parishes of the diocese (Diocese portal; empty for the Parish portal).</summary>
        public List<CircularLookupResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// A circular that can be superseded (dbo.usp_Circular_Manage ActionId 13).
    /// </summary>
    public class CircularSupersedeOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the circular number.</summary>
        public string CircularNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the issue date as yyyy-MM-dd.</summary>
        public string IssueDate { get; set; } = string.Empty;
    }

    /// <summary>
    /// One target parish of the acknowledgment report (dbo.usp_Circular_Manage ActionId 12, second result set).
    /// </summary>
    public class CircularAcknowledgmentRowResult
    {
        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the name of the parish.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 Acknowledged, 2 Pending, 3 Overdue.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the name of the user who acknowledged, or null.</summary>
        public string? AcknowledgedByName { get; set; }

        /// <summary>Gets or sets the acknowledgment instant (ISO 8601 UTC, ending in Z), or null.</summary>
        public string? AcknowledgedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish acknowledged after the due date.</summary>
        public bool IsLate { get; set; }
    }

    /// <summary>
    /// The answer of GetAcknowledgmentReport: the summary counts over every target parish and one page of the target parishes.
    /// </summary>
    public class CircularAcknowledgmentReportResult
    {
        /// <summary>Gets or sets the summary counts.</summary>
        public CircularAcknowledgmentSummaryResult Summary { get; set; } = new();

        /// <summary>Gets or sets the page of the target parishes and the filtered total count.</summary>
        public PagedResult<CircularAcknowledgmentRowResult> Page { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of the insert, update, delete, set-status and acknowledge actions of dbo.usp_Circular_Manage.
    /// </summary>
    public class CircularSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an insert or a file add (positive), 1 after an update, delete, status change or acknowledgment, or a CircularSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove-file action (dbo.usp_Circular_Manage ActionId 8): the result and the stored file the service deletes.
    /// </summary>
    public class CircularFileRemoveResult: CircularSaveResult
    {
        /// <summary>Gets or sets the stored name of the removed file, or null.</summary>
        public string? StoredName { get; set; }
    }

    /// <summary>
    /// The outcome row of the add-file action (dbo.usp_Circular_Manage ActionId 7): the result and the replaced circular file the service deletes.
    /// </summary>
    public class CircularFileReplaceResult: CircularSaveResult
    {
        /// <summary>Gets or sets the stored name of the replaced circular file, or null.</summary>
        public string? PreviousStoredName { get; set; }
    }

    /// <summary>
    /// A stored file of a visible circular (dbo.usp_Circular_Manage ActionId 9): the name under the Circulars folder, the original name and the content type.
    /// </summary>
    public class CircularStoredFileResult
    {
        /// <summary>Gets or sets the stored file name.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the original file name.</summary>
        public string? OriginalName { get; set; }

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of dbo.usp_Circular_Manage (an insert or a file add returns the new id when positive); the shared values are those of News and Newsletter.
    /// </summary>
    public enum CircularSaveStatus
    {
        /// <summary>The status change is not a withdraw of a Published circular or a republish of a Withdrawn one.</summary>
        StatusChangeInvalid = -13,

        /// <summary>The visible circular cannot be acknowledged: a parish circular, no acknowledgment required, or not Published.</summary>
        NotAcknowledgeable = -12,

        /// <summary>The parish has already acknowledged the circular.</summary>
        AlreadyAcknowledged = -11,

        /// <summary>The circular number is used by a live circular of the same owner.</summary>
        NumberUsed = -10,

        /// <summary>A Published circular has no circular file (an insert, an update or a republish), or the circular file of a Published or Withdrawn circular was to be removed.</summary>
        FileRequired = -9,

        /// <summary>The circular already holds the most attachments.</summary>
        TooManyAttachments = -8,

        /// <summary>A target parish is not a live main parish of the diocese, or a diocese circular has no target parish and is not for all parishes.</summary>
        ParishInvalid = -7,

        /// <summary>An audience role is not offered by the portal.</summary>
        RoleInvalid = -6,

        /// <summary>The category is not a live system category or one of the diocese.</summary>
        CategoryInvalid = -5,

        /// <summary>The circular to supersede is not a live circular of the owner, is already superseded, or would make a cycle.</summary>
        SupersedesInvalid = -4,

        /// <summary>The language is not an active language.</summary>
        LanguageInvalid = -3,

        /// <summary>The issuer is not a live system issuer or one of the diocese.</summary>
        IssuerInvalid = -2,

        /// <summary>The circular is not one the caller may change or see (another scope, deleted, missing, or no Read/Write right), or a removal found no file.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
