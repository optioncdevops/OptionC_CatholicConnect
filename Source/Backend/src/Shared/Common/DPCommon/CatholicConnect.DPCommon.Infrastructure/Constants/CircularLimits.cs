namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the Circulars feature shared by the Diocese and Parish portals (dbo.Circular and its tables, script 165). The lengths equal the columns; the
    /// validators, the parameter sizes and the file checks all use them, and the frontend mirrors them. The values Circulars shares with News and Newsletter (title, short
    /// description, rich text length, file names and signatures, the date format, the sort keys title, status and publishAt, issueDate, the year range, the sources and the
    /// Read/Write right) are read from NewsLimits and NewsletterLimits.
    /// </summary>
    public static class CircularLimits
    {
        /// <summary>The longest circular number (nvarchar(50)); an empty number is assigned by the server as {yyyy}/{NNN}.</summary>
        public const int CircularNumberMaxLength = 50;

        /// <summary>The characters a circular number may hold: letters, digits, spaces and . - / (`CIR/2026/001`; QA Communication report 2026-12-18).</summary>
        public const string CircularNumberPattern = "^[A-Za-z0-9 ./-]*$";

        /// <summary>The longest read-out instruction (nvarchar(300)), for example "Read at all Masses on 6 December 2026".</summary>
        public const int ReadOutInstructionMaxLength = 300;

        /// <summary>The status of a draft circular (the smallest).</summary>
        public const int StatusDraft = 1;

        /// <summary>The status of a published circular.</summary>
        public const int StatusPublished = 2;

        /// <summary>The status of a withdrawn circular (the largest): still visible to its readers with a badge, no longer acknowledgeable.</summary>
        public const int StatusWithdrawn = 3;

        /// <summary>The largest circular file, in bytes (10 MB, the request body limit of the gateway).</summary>
        public const int MaxCircularFileBytes = 10 * 1024 * 1024;

        /// <summary>The largest attachment, in bytes (10 MB, the request body limit of the gateway).</summary>
        public const int MaxAttachmentBytes = 10 * 1024 * 1024;

        /// <summary>The most attachments of a circular (the procedure answers -8 beyond it).</summary>
        public const int MaxAttachments = 10;

        /// <summary>The sort key of the circular number.</summary>
        public const string SortByNumber = "number";

        /// <summary>The sort key of the category name.</summary>
        public const string SortByCategory = "category";

        /// <summary>The sort key of the issued-by name.</summary>
        public const string SortByIssuedBy = "issuedBy";

        /// <summary>The sort key of the parish name in the acknowledgment report (the default).</summary>
        public const string SortByParishName = "parishName";

        /// <summary>The sort key of the acknowledgment instant in the acknowledgment report.</summary>
        public const string SortByAcknowledgedAt = "acknowledgedAt";

        /// <summary>The acknowledgment status of a report row that acknowledged (the smallest).</summary>
        public const int AcknowledgmentAcknowledged = 1;

        /// <summary>The acknowledgment status of a report row that is still pending and not yet past the due date.</summary>
        public const int AcknowledgmentPending = 2;

        /// <summary>The acknowledgment status of a report row that is pending after the due date (the largest).</summary>
        public const int AcknowledgmentOverdue = 3;

        /// <summary>The Circulars menu feature of the Diocese portal (Diocese.ModuleFeature 62, DioceseFeature.Circulars; script 165).</summary>
        public const int DioceseCircularFeatureId = 62;

        /// <summary>The Circulars menu feature of the Parish portal (Parish.ModuleFeature 116, ParishFeature.Circulars; script 165).</summary>
        public const int ParishCircularFeatureId = 116;
    }

    /// <summary>
    /// The kinds of the files of a circular (dbo.CircularFile.Kind). The values are stored and never change.
    /// </summary>
    public enum CircularFileKind
    {
        /// <summary>An attachment (PDF, PNG or JPEG, at most 10 MB, at most 10 per circular).</summary>
        Attachment = 1,

        /// <summary>The circular file (one PDF of at most 10 MB per circular: a new upload replaces the previous one; required to publish).</summary>
        CircularFile = 2
    }

    /// <summary>
    /// The portal a Circulars request comes through, fixed by the calling controller (never taken from the token or the request): it selects the right check (the portal's
    /// usp_ModuleRight_GetAccess and Circulars feature) and the token must belong to it (a Diocese portal token has no parish, a Parish portal token has one).
    /// </summary>
    public enum CircularPortal
    {
        /// <summary>The Diocese portal (Diocese API, CircularController, feature 62).</summary>
        Diocese = 1,

        /// <summary>The Parish portal (Parish API, CircularController, feature 116).</summary>
        Parish = 2
    }
}
