namespace CatholicConnect.Parish.Infrastructure.Models.Output.DocumentCenter
{
    /// <summary>
    /// An active category of the Documents Center with the number of its live documents (Parish.usp_DocumentCenter_Manage ActionId 1).
    /// </summary>
    public class CenterCategoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the number of live documents (published, inside their days) in the category.</summary>
        public int DocumentCount { get; set; }
    }

    /// <summary>
    /// One live document as a parishioner sees it (Parish.usp_DocumentCenter_Manage ActionId 1 and 2). Every detail the staff chose to hide is null (decision D4):
    /// it never leaves the API.
    /// </summary>
    public class CenterDocumentResult
    {
        /// <summary>Gets or sets the identifier (PreviewDocument, DownloadDocument).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the access mode: 1 View Only (preview only), 2 View And Download, 3 Link, 4 Online Form (phase DC3: open it with GetCenterForm).</summary>
        public byte AccessMode { get; set; }

        /// <summary>Gets or sets a value indicating whether the document is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the link of a Link document (a portal page starting with / or an https address), or null.</summary>
        public string? LinkUrl { get; set; }

        /// <summary>Gets or sets the description, or null when hidden or empty.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the type of the shown file (pdf, docx, xlsx, doc, xls, jpg, png), or null when hidden or for a Link document.</summary>
        public string? FileType { get; set; }

        /// <summary>Gets or sets the size of the shown file in bytes, or null when hidden or for a Link document.</summary>
        public int? FileSizeBytes { get; set; }

        /// <summary>Gets or sets the last change (UTC), or null when hidden.</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Gets or sets the name of the user who added the document, or null when hidden.</summary>
        public string? UploadedBy { get; set; }

        /// <summary>Gets or sets the tag, or null when hidden, empty or past its tag date.</summary>
        public string? TagText { get; set; }

        /// <summary>Gets or sets the original file name of the default file, saved as the name of a download; null unless the document is View And Download.</summary>
        public string? FileName { get; set; }

        /// <summary>Gets or sets the languages of the current files, or null when hidden or for a Link document.</summary>
        public List<CenterLanguageResult>? Languages { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in user saved (starred) the document (phase DC2).</summary>
        public bool IsSaved { get; set; }

        /// <summary>Gets or sets a value indicating whether the PDF is pre-filled with the signed-in user's own data when opened (phase DC3).</summary>
        public bool IsPersonalised { get; set; }
    }

    /// <summary>
    /// One language of the current files of a document: its id and name and, for a View And Download document, the original name of that language's file.
    /// </summary>
    public class CenterLanguageResult: LookupResult
    {
        /// <summary>Gets or sets the original file name of the language's file, saved as the name of a download; null unless the document is View And Download.</summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// One language of a document of a page (Parish.usp_DocumentCenter_Manage ActionId 1 and 2): only for the documents that show their languages.
    /// </summary>
    public class CenterDocumentLanguageResult: CenterLanguageResult
    {
        /// <summary>Gets or sets the document the language belongs to.</summary>
        public int DocumentId { get; set; }
    }

    /// <summary>
    /// The opening view of the Documents Center (Parish.usp_DocumentCenter_Manage ActionId 1): the active categories with their counts and the featured documents.
    /// </summary>
    public class DocumentCenterSummaryResult
    {
        /// <summary>Gets or sets the active categories of the parish, by display order and name.</summary>
        public List<CenterCategoryResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the live featured documents (at most four), newest first.</summary>
        public List<CenterDocumentResult> Featured { get; set; } = [];

        /// <summary>Gets or sets the languages the current files of the live documents are in, by id (the choices of the Language filter).</summary>
        public List<LookupResult> Languages { get; set; } = [];

        /// <summary>Gets or sets the number of live documents the signed-in user saved (the Saved entry; phase DC2).</summary>
        public int SavedCount { get; set; }

        /// <summary>Gets or sets the number of the signed-in user's downloads of the last 90 days (the My Downloads entry; phase DC2).</summary>
        public int DownloadCount { get; set; }
    }

    /// <summary>
    /// The counts of the Documents Center summary (Parish.usp_DocumentCenter_Manage ActionId 1, fifth result set).
    /// </summary>
    public class CenterCountsResult
    {
        /// <summary>Gets or sets the number of live documents the signed-in user saved.</summary>
        public int SavedCount { get; set; }

        /// <summary>Gets or sets the number of the signed-in user's downloads of the last 90 days.</summary>
        public int DownloadCount { get; set; }
    }

    /// <summary>
    /// One page of the Documents Center list (Parish.usp_DocumentCenter_Manage ActionId 2) and, only when the page is empty, the parish office phone the service
    /// names in the empty-state message (section 5.3).
    /// </summary>
    public class CenterDocumentPageResult: PagedResult<CenterDocumentResult>
    {
        /// <summary>Gets or sets the parish office phone (the landline, else the mobile of the parish profile) when no document matches, else null.</summary>
        public string? OfficePhone { get; set; }
    }

    /// <summary>
    /// One of the signed-in user's downloads of the last 90 days (Parish.usp_DocumentCenter_Manage ActionId 7, My Downloads, BR-10). Id is the document.
    /// </summary>
    public class MyDownloadResult: DocumentTitleResult
    {
        /// <summary>Gets or sets the identifier of the download (the row key; one document may be downloaded more than once).</summary>
        public long ActivityId { get; set; }

        /// <summary>Gets or sets when the file was downloaded (UTC).</summary>
        public DateTime DownloadedAt { get; set; }

        /// <summary>Gets or sets the language of the downloaded file while the document still has a current file in it (DownloadDocument languageId), else null.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the name of the language of the downloaded file.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the document can be downloaded again: still live, published, View And Download and not deleted.</summary>
        public bool CanDownloadAgain { get; set; }
    }

    /// <summary>
    /// The file of a live document for a preview or a download (Parish.usp_DocumentCenter_Manage ActionId 3): the outcome, the document and the file row, and
    /// the stored file.
    /// </summary>
    public class CenterDocumentFileResult: DocumentStoredFileResult
    {
        /// <summary>Gets or sets the outcome: 1 allowed, or a DocumentFileAccess refusal.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the document.</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the file row (Parish.DocumentFile.Id) recorded with the activity.</summary>
        public int FileId { get; set; }

        /// <summary>Gets or sets a value indicating whether the document is personalised: a PDF file is pre-filled with the user's own data (phase DC3).</summary>
        public bool IsPersonalised { get; set; }

        /// <summary>Gets or sets the access mode of the document (DocumentLimits.AccessModeViewOnly, AccessModeViewAndDownload, ...; script 923, phase DC4): a
        /// View Only preview is watermarked. 0 before script 923 is applied, which the service treats as View Only (the preview is watermarked).</summary>
        public byte AccessMode { get; set; }
    }

    /// <summary>
    /// The outcomes of the file lookup of the Documents Center (Parish.usp_DocumentCenter_Manage ActionId 3).
    /// </summary>
    public enum DocumentFileAccess
    {
        /// <summary>An Online Form document has no file (answered 422; phase DC3).</summary>
        OnlineForm = -8,

        /// <summary>A View Only document was asked for as a download (answered 403).</summary>
        ViewOnly = -7,

        /// <summary>A Link document has no file (answered 422).</summary>
        LinkDocument = -6,

        /// <summary>No live document of the parish, or no current file in the language.</summary>
        NotFound = 0,

        /// <summary>The file may be served.</summary>
        Allowed = 1
    }
}
