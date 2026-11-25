namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.Circular
{
    /// <summary>
    /// Input DTO to add a circular (Diocese and Parish portals). Bound from the JSON body of SaveCircular. The diocese, the parish, the author of the row and the right come from
    /// the token, never from this body; the Parish portal ignores AllParishes, ParishIds and the acknowledgment (a parish circular reaches its own parish only and is never
    /// acknowledged). The service sanitizes the content.
    /// </summary>
    public class CircularDTO
    {
        /// <summary>Gets or sets the circular number (at most 50 characters), or null or empty for a number the server assigns ({yyyy}/{NNN}); kept on update when empty.</summary>
        public string? CircularNumber { get; set; }

        /// <summary>Gets or sets the title, the subject (required, at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the issue date as yyyy-MM-dd (required).</summary>
        public string IssueDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the issuer (a live system issuer or one of the diocese).</summary>
        public int IssuedById { get; set; }

        /// <summary>Gets or sets the category (a live system category or one of the diocese).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the language (an active dbo.Language row), or null.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the short description (required, at most 500 characters, plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the content (rich text, sanitized by the service, at most 100,000 characters after sanitizing), or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the effective date as yyyy-MM-dd (not before the issue date), or null.</summary>
        public string? EffectiveDate { get; set; }

        /// <summary>Gets or sets the read-out instruction (at most 300 characters), or null.</summary>
        public string? ReadOutInstruction { get; set; }

        /// <summary>Gets or sets a value indicating whether every target parish must acknowledge the circular (diocese circulars only).</summary>
        public bool IsAcknowledgmentRequired { get; set; }

        /// <summary>Gets or sets the acknowledgment due date as yyyy-MM-dd (required with IsAcknowledgmentRequired, not before the issue date), or null.</summary>
        public string? AcknowledgmentDueDate { get; set; }

        /// <summary>Gets or sets the earlier circular of the same owner this one supersedes, or null.</summary>
        public int? SupersedesId { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Withdrawn. A Published circular needs its circular file (upload it after the first save).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the instant the circular is published from (ISO 8601, UTC; required).</summary>
        public DateTimeOffset? PublishAt { get; set; }

        /// <summary>Gets or sets the instant the circular expires at (ISO 8601, UTC; after PublishAt), or null for no end.</summary>
        public DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the circular is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese circular reaches every parish of the diocese (Diocese portal only).</summary>
        public bool AllParishes { get; set; }

        /// <summary>Gets or sets the target parishes of a diocese circular when AllParishes is false (Diocese portal only).</summary>
        public List<int> ParishIds { get; set; } = [];

        /// <summary>Gets or sets the audience roles; none means every user of the scope.</summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update a circular: the same values plus the identifier. Bound from the JSON body of UpdateCircular.
    /// </summary>
    public class CircularUpdateDTO: CircularDTO
    {
        /// <summary>Gets or sets the identifier of the circular to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO that names one circular: the body of AcknowledgeCircular (Parish portal).
    /// </summary>
    public class CircularIdDTO
    {
        /// <summary>Gets or sets the identifier of the circular.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of SetCircularStatus: the circular and its new status (3 withdraws a Published circular, 2 republishes a Withdrawn one). Bound from the JSON body.
    /// </summary>
    public class CircularStatusDTO: CircularIdDTO
    {
        /// <summary>Gets or sets the new status: 2 Published (republish) or 3 Withdrawn (withdraw).</summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// Query of the circular list: the shared paging, search (prefix of the number or the title) and sort (issueDate, number, title, status, publishAt) and the filters. Bound
    /// from the query string of GetCircularList.
    /// </summary>
    public class CircularQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category to list, or null for all.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the issuer to list, or null for all.</summary>
        public int? IssuedById { get; set; }

        /// <summary>Gets or sets the year of the issue date to list, or null for all.</summary>
        public int? Year { get; set; }

        /// <summary>Gets or sets the status to list (1 Draft, 2 Published, 3 Withdrawn), or null for all.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets the language to list, or null for all.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the featured filter, or null for all.</summary>
        public bool? IsFeatured { get; set; }

        /// <summary>Gets or sets the source of the Parish portal list: 0 all, 1 the own parish, 2 the diocese; null is all (ignored by the Diocese portal).</summary>
        public int? Source { get; set; }

        /// <summary>Gets or sets a value indicating whether the Parish portal lists only the diocese circulars its parish still has to acknowledge (ignored by the Diocese portal).</summary>
        public bool? PendingAcknowledgment { get; set; }
    }

    /// <summary>
    /// Query of the acknowledgment report of a diocese circular (Diocese portal): the shared paging, search (prefix of the parish name) and sort (parishName, acknowledgedAt), the
    /// circular and the status filter. Bound from the query string of GetAcknowledgmentReport.
    /// </summary>
    public class CircularAcknowledgmentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the circular.</summary>
        public int CircularId { get; set; }

        /// <summary>Gets or sets the status to list (1 Acknowledged, 2 Pending, 3 Overdue), or null for all.</summary>
        public int? Status { get; set; }
    }

    /// <summary>
    /// Query of the supersede options: a prefix of the number or the title, and the circular being edited (left out with the circulars that supersede it). Bound from the query
    /// string of GetSupersedeOptions.
    /// </summary>
    public class CircularSupersedeQueryDTO
    {
        /// <summary>Gets or sets the prefix of the number or the title, or null for the latest circulars.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the circular being edited, or null for a new circular.</summary>
        public int? ExcludeId { get; set; }
    }

    /// <summary>
    /// The fields of a circular upload: the circular and the file. Bound from a multipart form; the circular file and the attachments each have their own type (and validator).
    /// </summary>
    public class CircularUploadDTO
    {
        /// <summary>Gets or sets the identifier of the circular.</summary>
        public int CircularId { get; set; }

        /// <summary>Gets or sets the file (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of the circular file upload: the circular and one PDF of at most 10 MB, replacing the previous circular file. Bound from the multipart form of
    /// UploadCircularFile.
    /// </summary>
    public class CircularFileUploadDTO: CircularUploadDTO
    {
    }

    /// <summary>
    /// Input DTO of an attachment upload: the circular and one PDF, PNG or JPEG file of at most 10 MB. Bound from the multipart form of UploadAttachment.
    /// </summary>
    public class CircularAttachmentUploadDTO: CircularUploadDTO
    {
    }

    /// <summary>
    /// The key of a stored file of a circular the service hands to the repository: the circular, the kind and (an attachment) the file.
    /// </summary>
    public class CircularFileKeyDTO
    {
        /// <summary>Gets or sets the identifier of the circular.</summary>
        public int CircularId { get; set; }

        /// <summary>Gets or sets the kind: CircularFileKind.CircularFile or CircularFileKind.Attachment.</summary>
        public CircularFileKind Kind { get; set; }

        /// <summary>Gets or sets the attachment, or null for the circular file.</summary>
        public int? FileId { get; set; }
    }

    /// <summary>
    /// The stored file the service hands to the repository after it saved the bytes: the circular, the kind, the names, the content type and the size (never a value of the
    /// client: the stored name and the content type are chosen by the server from the file's signature).
    /// </summary>
    public class CircularFileStoreDTO
    {
        /// <summary>Gets or sets the identifier of the circular.</summary>
        public int CircularId { get; set; }

        /// <summary>Gets or sets the kind of the file.</summary>
        public CircularFileKind Kind { get; set; }

        /// <summary>Gets or sets the original file name, without a folder.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen file name under the Circulars folder.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type taken from the signature.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }
}
