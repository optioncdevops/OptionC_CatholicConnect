namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.Newsletter
{
    /// <summary>
    /// Input DTO to add a newsletter (Diocese and Parish portals). Bound from the JSON body of SaveNewsletter. The diocese, the parish, the author of the row and the right come
    /// from the token, never from this body; the Parish portal ignores AllParishes and ParishIds (a parish newsletter reaches its own parish only). The service clears the
    /// external link of a File newsletter.
    /// </summary>
    public class NewsletterDTO
    {
        /// <summary>Gets or sets the publication (a live system publication or one of the diocese).</summary>
        public int PublicationId { get; set; }

        /// <summary>Gets or sets the title (required, at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the issue period ("Summer/Fall 2026"), or null (at most 100 characters).</summary>
        public string? IssuePeriod { get; set; }

        /// <summary>Gets or sets the issue date as yyyy-MM-dd (required).</summary>
        public string IssueDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description, or null (at most 500 characters, plain text).</summary>
        public string? ShortDescription { get; set; }

        /// <summary>Gets or sets the source type: 1 File, 2 External Link.</summary>
        public int SourceType { get; set; }

        /// <summary>Gets or sets the absolute http or https link of an External Link newsletter (required then, at most 500 characters); cleared for a File newsletter.</summary>
        public string? ExternalUrl { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the current issue of its publication (setting it clears the other current issue of the same owner).</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived. A Published File newsletter needs its file (upload it after the first save).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the instant the newsletter is published from (ISO 8601, UTC; required).</summary>
        public DateTimeOffset? PublishAt { get; set; }

        /// <summary>Gets or sets the instant the newsletter expires at (ISO 8601, UTC; after PublishAt), or null for no end.</summary>
        public DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the newsletter is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese newsletter reaches every parish of the diocese (Diocese portal only).</summary>
        public bool AllParishes { get; set; }

        /// <summary>Gets or sets the target parishes of a diocese newsletter when AllParishes is false (Diocese portal only).</summary>
        public List<int> ParishIds { get; set; } = [];

        /// <summary>Gets or sets the audience roles; none means every user of the scope.</summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update a newsletter: the same values plus the identifier. Bound from the JSON body of UpdateNewsletter.
    /// </summary>
    public class NewsletterUpdateDTO: NewsletterDTO
    {
        /// <summary>Gets or sets the identifier of the newsletter to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of SetCurrentNewsletter: the newsletter and whether it becomes (or stops being) the current issue of its publication. Bound from the JSON body.
    /// </summary>
    public class NewsletterCurrentDTO
    {
        /// <summary>Gets or sets the identifier of the newsletter.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the newsletter is the current issue (true clears the other current issue of the same publication and owner).</summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// Query of the newsletter list: the shared paging, search (prefix of the title) and sort (issueDate, title, status, publishAt) and the filters. Bound from the query string
    /// of GetNewsletterList.
    /// </summary>
    public class NewsletterQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the publication to list, or null for all.</summary>
        public int? PublicationId { get; set; }

        /// <summary>Gets or sets the status to list (1 Draft, 2 Published, 3 Archived), or null for all.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets the featured filter, or null for all.</summary>
        public bool? IsFeatured { get; set; }

        /// <summary>Gets or sets the current-issue filter, or null for all.</summary>
        public bool? IsCurrent { get; set; }

        /// <summary>Gets or sets the year of the issue date to list, or null for all.</summary>
        public int? Year { get; set; }

        /// <summary>Gets or sets the source of the Parish portal list: 0 all, 1 the own parish, 2 the diocese; null is all (ignored by the Diocese portal).</summary>
        public int? Source { get; set; }
    }

    /// <summary>
    /// The fields of a newsletter upload: the newsletter and the file. Bound from a multipart form; the cover and the issue file each have their own type (and validator).
    /// </summary>
    public class NewsletterUploadDTO
    {
        /// <summary>Gets or sets the identifier of the newsletter.</summary>
        public int NewsletterId { get; set; }

        /// <summary>Gets or sets the file (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of the cover upload: the newsletter and one PNG or JPEG image of at most 5 MB. Bound from the multipart form of UploadCover.
    /// </summary>
    public class NewsletterCoverUploadDTO: NewsletterUploadDTO
    {
    }

    /// <summary>
    /// Input DTO of the issue file upload: the newsletter and one PDF, PNG or JPEG file of at most 10 MB, replacing the previous issue file. Bound from the multipart form of
    /// UploadIssueFile.
    /// </summary>
    public class NewsletterIssueFileUploadDTO: NewsletterUploadDTO
    {
    }

    /// <summary>
    /// The stored file the service hands to the repository after it saved the bytes: the newsletter, the names, the content type and the size (never a value of the client: the
    /// stored name and the content type are chosen by the server from the file's signature).
    /// </summary>
    public class NewsletterFileStoreDTO
    {
        /// <summary>Gets or sets the identifier of the newsletter.</summary>
        public int NewsletterId { get; set; }

        /// <summary>Gets or sets the original file name, without a folder.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen file name under the Newsletters folder.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type taken from the signature.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }
}
