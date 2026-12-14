namespace CatholicConnect.Parish.Infrastructure.Models.Output.DocumentLibrary
{
    /// <summary>
    /// A document category of the parish with the number of its documents (Parish.usp_DocumentCategory_Manage ActionId 4 and 5).
    /// </summary>
    public class DocumentCategoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the display order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the category is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of documents (not deleted, any status) in the category.</summary>
        public int DocumentCount { get; set; }
    }

    /// <summary>
    /// The lists of the document form and the library filters (Parish.usp_Document_Manage ActionId 6): the active categories, the active languages, the access
    /// modes and the statuses (each Id and Name).
    /// </summary>
    public class DocumentLibraryOptionsResult
    {
        /// <summary>Gets or sets the active categories of the parish, by display order and name.</summary>
        public List<LookupResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the active languages (dbo.Language).</summary>
        public List<LookupResult> Languages { get; set; } = [];

        /// <summary>Gets or sets the access modes: 1 View Only, 2 View And Download, 3 Link.</summary>
        public List<LookupResult> AccessModes { get; set; } = [];

        /// <summary>Gets or sets the statuses: 1 Draft, 2 Published.</summary>
        public List<LookupResult> Statuses { get; set; } = [];
    }

    /// <summary>
    /// The columns of a library document the grid and the form share.
    /// </summary>
    public class DocumentBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the access mode: 1 View Only, 2 View And Download, 3 Link.</summary>
        public byte AccessMode { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the document is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the first day the document is shown, or null.</summary>
        public DateTime? PublishFrom { get; set; }

        /// <summary>Gets or sets the last day the document is shown, or null.</summary>
        public DateTime? ExpireOn { get; set; }

        /// <summary>Gets or sets the number of previews by parishioners.</summary>
        public int ViewCount { get; set; }

        /// <summary>Gets or sets the number of downloads by parishioners.</summary>
        public int DownloadCount { get; set; }

        /// <summary>Gets or sets the last change (UTC): the update, else the creation.</summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// One row of the library grid (Parish.usp_Document_Manage ActionId 5).
    /// </summary>
    public class DocumentListResult: DocumentBaseResult
    {
        /// <summary>Gets or sets the names of the languages of the current files, comma separated, or null for a Link document.</summary>
        public string? Languages { get; set; }

        /// <summary>Gets or sets the number of current files.</summary>
        public int FileCount { get; set; }
    }

    /// <summary>
    /// One library document with every column, its current files and its counts (Parish.usp_Document_Manage ActionId 4).
    /// </summary>
    public class DocumentResult: DocumentBaseResult
    {
        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the link of a Link document, or null.</summary>
        public string? LinkUrl { get; set; }

        /// <summary>Gets or sets the search keywords, or null.</summary>
        public string? Keywords { get; set; }

        /// <summary>Gets or sets the tag text, or null.</summary>
        public string? TagText { get; set; }

        /// <summary>Gets or sets the last day the tag is shown, or null.</summary>
        public DateTime? TagDate { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the description.</summary>
        public bool ShowDescription { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the file type.</summary>
        public bool ShowFileType { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the file size.</summary>
        public bool ShowFileSize { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the updated date.</summary>
        public bool ShowUpdatedDate { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the languages.</summary>
        public bool ShowLanguage { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see who uploaded the document.</summary>
        public bool ShowUploadedBy { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the tag.</summary>
        public bool ShowTag { get; set; }

        /// <summary>Gets or sets a value indicating whether the parishioners are reminded before the due date (the tag date; phase DC2).</summary>
        public bool RemindDue { get; set; }

        /// <summary>Gets or sets the name of the user who added the document, or null.</summary>
        public string? CreatedByName { get; set; }

        /// <summary>Gets or sets the current files, one per language.</summary>
        public List<DocumentFileResult> Files { get; set; } = [];
    }

    /// <summary>
    /// One current file of a document (Parish.usp_Document_Manage ActionId 4, second result set); the stored file name is never returned.
    /// </summary>
    public class DocumentFileResult
    {
        /// <summary>Gets or sets the identifier of the file (GetLibraryDocumentFile, RemoveDocumentFile).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the language.</summary>
        public int LanguageId { get; set; }

        /// <summary>Gets or sets the name of the language.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the extension, with its dot.</summary>
        public string FileExtension { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets when the file was uploaded (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The stored file of a document file row the service reads from the file folder: the server's name, the client's name and the media type.
    /// </summary>
    public class DocumentStoredFileResult
    {
        /// <summary>Gets or sets the file name under the parish's document folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (the download name).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the media type the file is served with.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the writes of Parish.usp_DocumentCategory_Manage and Parish.usp_Document_Manage.
    /// </summary>
    public class DocumentOutcomeResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 when done, or a DocumentSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of a document insert or status change (Parish.usp_Document_Manage ActionId 1 and 8, phase DC2): the result and the number of portal
    /// notifications written to the parishioners (section 9; 0 when none was asked for or the document is not live today).
    /// </summary>
    public class DocumentPublishOutcomeResult: DocumentOutcomeResult
    {
        /// <summary>Gets or sets the number of parishioners notified.</summary>
        public int NotifiedCount { get; set; }
    }

    /// <summary>
    /// The columns every document row of the DC2 reports and of My Downloads shows: the document, its title and its category name.
    /// </summary>
    public class DocumentTitleResult
    {
        /// <summary>Gets or sets the document identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One preview or download of a document (Parish.usp_Document_Manage ActionId 10, the who-viewed list of section 4.5).
    /// </summary>
    public class DocumentActivityResult
    {
        /// <summary>Gets or sets the identifier of the activity row.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the user who previewed or downloaded.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first and last name of the user.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>Gets or sets the activity: 1 Preview, 2 Download (DocumentLimits).</summary>
        public byte ActivityType { get; set; }

        /// <summary>Gets or sets the language of the file that was served.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Gets or sets when it happened (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// A portal page a Link document may open (Parish.usp_Document_Manage ActionId 11): a menu page every parishioner (the Member role) can open in the parish.
    /// </summary>
    public class DocumentPortalPageResult
    {
        /// <summary>Gets or sets the menu feature (Parish.ModuleFeature.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title of the page.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page (starts with /), stored as the link of the document.</summary>
        public string RoutePath { get; set; } = string.Empty;
    }

    /// <summary>
    /// One document of the activity report of a period (Parish.usp_Document_Manage ActionId 12, section 10).
    /// </summary>
    public class DocumentActivityReportResult: DocumentTitleResult
    {
        /// <summary>Gets or sets the status: 1 Draft, 2 Published.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the number of previews in the period.</summary>
        public int PreviewCount { get; set; }

        /// <summary>Gets or sets the number of downloads in the period.</summary>
        public int DownloadCount { get; set; }

        /// <summary>Gets or sets the number of distinct users who previewed or downloaded in the period.</summary>
        public int UserCount { get; set; }

        /// <summary>Gets or sets the last preview or download in the period (UTC), or null.</summary>
        public DateTime? LastActivityAt { get; set; }
    }

    /// <summary>
    /// One published document that expires in the next 30 days (Parish.usp_Document_Manage ActionId 13, section 10).
    /// </summary>
    public class ExpiringDocumentResult: DocumentTitleResult
    {
        /// <summary>Gets or sets the status (always 2 Published here).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the document is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the last day the document is shown.</summary>
        public DateTime ExpireOn { get; set; }

        /// <summary>Gets or sets the days from today (the server's day) to the expiry day; 0 when it expires today.</summary>
        public int DaysLeft { get; set; }
    }

    /// <summary>
    /// The outcome of one round of the due-date reminder job (Parish.usp_DocumentReminder_Send).
    /// </summary>
    public class DocumentReminderResult
    {
        /// <summary>Gets or sets the number of documents reminded.</summary>
        public int Documents { get; set; }

        /// <summary>Gets or sets the number of notifications written.</summary>
        public int Notifications { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_DocumentCategory_Manage and Parish.usp_Document_Manage.
    /// </summary>
    public enum DocumentSaveStatus
    {
        /// <summary>The parish has a live category with the name, or a live document with the title.</summary>
        Exists = -99,

        /// <summary>A link to a portal page (starting with /) that is not a page every parishioner can open (Parish.fn_DocumentPortalPage, phase DC2).</summary>
        LinkPageInvalid = -8,

        /// <summary>The only current file of a View Only or View And Download document cannot be removed.</summary>
        LastFile = -7,

        /// <summary>The files do not fit the access mode (a file with a Link document, no file left for a file document, a View Only file that is not a PDF, JPG or PNG file).</summary>
        FilesDoNotFitMode = -6,

        /// <summary>The parish already has the most featured published documents (DocumentLimits.MaxFeatured).</summary>
        FeaturedLimit = -5,

        /// <summary>The category holds documents and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The language is not active.</summary>
        LanguageInvalid = -3,

        /// <summary>The category is not a live, active category of the parish.</summary>
        CategoryInvalid = -2,

        /// <summary>Not found (the parish is gone, or the row is not a live row of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
