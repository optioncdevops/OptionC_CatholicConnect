namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.Newsletter
{
    /// <summary>
    /// One row of the newsletter list (dbo.usp_Newsletter_Manage ActionId 5): the columns every answer of a newsletter shows. The dates are text on the wire: IssueDate
    /// yyyy-MM-dd, PublishAt ISO 8601 UTC ending in Z (the procedure formats them).
    /// </summary>
    public class NewsletterListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the publication.</summary>
        public string PublicationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the issue period, or null.</summary>
        public string? IssuePeriod { get; set; }

        /// <summary>Gets or sets the issue date as yyyy-MM-dd.</summary>
        public string IssueDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the source type: 1 File, 2 External Link.</summary>
        public int SourceType { get; set; }

        /// <summary>Gets or sets the external link of an External Link newsletter, or null (the Open button of the list and the Current Issues strip).</summary>
        public string? ExternalUrl { get; set; }

        /// <summary>Gets or sets a value indicating whether the newsletter has its issue file.</summary>
        public bool HasFile { get; set; }

        /// <summary>Gets or sets a value indicating whether the newsletter has a cover.</summary>
        public bool HasCover { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the current issue of its publication.</summary>
        public bool IsCurrent { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the publish instant (ISO 8601 UTC, ending in Z).</summary>
        public string PublishAt { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the newsletter is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether the newsletter is a diocese newsletter (read only in the Parish portal).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change the newsletter (its own scope and Read/Write on the feature).</summary>
        public bool IsEditable { get; set; }
    }

    /// <summary>
    /// The newsletter of GetNewsletterById (dbo.usp_Newsletter_Manage ActionId 4, first result set): the list columns and every other column of the form and the view. It has its
    /// own type so that the list call and the by-id call of the procedure never share a cached Dapper command setup.
    /// </summary>
    public class NewsletterResult: NewsletterListResult
    {
        /// <summary>Gets or sets the parish of a parish newsletter, or null for a diocese newsletter.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the publication.</summary>
        public int PublicationId { get; set; }

        /// <summary>Gets or sets the short description (plain text), or null.</summary>
        public string? ShortDescription { get; set; }

        /// <summary>Gets or sets the original name of the cover, or null.</summary>
        public string? CoverOriginalName { get; set; }

        /// <summary>Gets or sets the expiry instant (ISO 8601 UTC, ending in Z), or null.</summary>
        public string? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese newsletter reaches every parish.</summary>
        public bool AllParishes { get; set; }
    }

    /// <summary>
    /// An identifier and a name: a target parish, an audience role, or a parish or role of the options.
    /// </summary>
    public class NewsletterLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A publication of the options: system publications (offered in every diocese) are read only.
    /// </summary>
    public class NewsletterPublicationOptionResult: NewsletterLookupResult
    {
        /// <summary>Gets or sets a value indicating whether the publication is a system publication.</summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// The issue file of a newsletter (the bytes are served by GetIssueFile).
    /// </summary>
    public class NewsletterFileResult
    {
        /// <summary>Gets or sets the identifier of the file.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 2 issue file.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The answer of GetNewsletterById: the newsletter, its target parishes (Diocese portal), its audience roles and its issue file in one call.
    /// </summary>
    public class NewsletterDetailResult
    {
        /// <summary>Gets or sets the newsletter.</summary>
        public NewsletterResult Item { get; set; } = new();

        /// <summary>Gets or sets the target parishes of a diocese newsletter (empty for all parishes, a parish newsletter, or a Parish portal caller).</summary>
        public List<NewsletterLookupResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the audience roles (empty: every user of the scope).</summary>
        public List<NewsletterLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the issue file (none or one).</summary>
        public List<NewsletterFileResult> Files { get; set; } = [];
    }

    /// <summary>
    /// The answer of GetNewsletterOptions: the publications, the roles and (Diocese portal) the parishes the form offers.
    /// </summary>
    public class NewsletterOptionsResult
    {
        /// <summary>Gets or sets the publications offered to the diocese.</summary>
        public List<NewsletterPublicationOptionResult> Publications { get; set; } = [];

        /// <summary>Gets or sets the audience roles offered by the portal.</summary>
        public List<NewsletterLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the live main parishes of the diocese (Diocese portal; empty for the Parish portal).</summary>
        public List<NewsletterLookupResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the insert, update, delete and set-current actions of dbo.usp_Newsletter_Manage.
    /// </summary>
    public class NewsletterSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an insert or a file add (positive), 1 after an update, delete or set current, or a NewsletterSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove-file action (dbo.usp_Newsletter_Manage ActionId 8): the result and the stored file the service deletes.
    /// </summary>
    public class NewsletterFileRemoveResult: NewsletterSaveResult
    {
        /// <summary>Gets or sets the stored name of the removed file, or null.</summary>
        public string? StoredName { get; set; }
    }

    /// <summary>
    /// The outcome row of the add-file and set-cover actions (dbo.usp_Newsletter_Manage ActionIds 7 and 10): the result and the replaced issue file or the replaced or removed
    /// cover the service deletes.
    /// </summary>
    public class NewsletterFileReplaceResult: NewsletterSaveResult
    {
        /// <summary>Gets or sets the stored name of the replaced file, or null.</summary>
        public string? PreviousStoredName { get; set; }
    }

    /// <summary>
    /// A stored file of a visible newsletter (dbo.usp_Newsletter_Manage ActionId 9): the name under the Newsletters folder, the original name and the content type.
    /// </summary>
    public class NewsletterStoredFileResult
    {
        /// <summary>Gets or sets the stored file name.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the original file name.</summary>
        public string? OriginalName { get; set; }

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of dbo.usp_Newsletter_Manage (an insert or a file add returns the new id when positive); the shared values are those of News.
    /// </summary>
    public enum NewsletterSaveStatus
    {
        /// <summary>A Published File newsletter has no issue file (an insert or an update), or the issue file of a Published File newsletter was to be removed.</summary>
        FileRequired = -9,

        /// <summary>A target parish is not a live main parish of the diocese, or a diocese newsletter has no target parish and is not for all parishes.</summary>
        ParishInvalid = -7,

        /// <summary>An audience role is not offered by the portal.</summary>
        RoleInvalid = -6,

        /// <summary>The publication is not a live system publication or one of the diocese.</summary>
        PublicationInvalid = -5,

        /// <summary>The newsletter is not one the caller may change (another scope, deleted, missing, or no Read/Write right), or a removal found no file.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
