namespace CatholicConnect.Parish.Infrastructure.Models.Input.DocumentLibrary
{
    /// <summary>
    /// Input DTO to add a document category of the parish: the name (unique in the parish), the description, the display order and the active flag. The parish
    /// and the author are the token's. Bound from the JSON body of DocumentLibraryController.SaveDocumentCategory.
    /// </summary>
    public class DocumentCategoryDTO
    {
        /// <summary>Gets or sets the category name (required, at most 100 characters).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description (at most 250 characters), or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the display order (0 to 999; lower first).</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the category is offered and shown (an inactive category hides its documents from the Documents Center).</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to update a document category of the parish: the add fields and the identifier. Bound from the JSON body of DocumentLibraryController.UpdateDocumentCategory.
    /// </summary>
    public class DocumentCategoryUpdateDTO: DocumentCategoryDTO
    {
        /// <summary>Gets or sets the identifier of the category to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the document categories: the shared paging, search (the name contains the text) and sort (sortOrder, the default, name, documents or status), and
    /// an optional active filter. Bound from the query string of DocumentLibraryController.GetDocumentCategories.
    /// </summary>
    public class DocumentCategoryQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the active filter: true the active categories, false the inactive ones, null every category.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The fields every document save sends (add and update), bound from a multipart form: the category, the title (unique in the parish), the description, the
    /// access mode, the link of a Link document, the keywords, the tag, the featured flag, the publish and expiry days, the seven visible details (decision D4)
    /// and an optional file with its language. The parish and the author are the token's; the stored file name is the server's.
    /// </summary>
    public class DocumentBaseDTO
    {
        /// <summary>Gets or sets the category: a live, active category of the parish (an update may keep the current one even when it was deactivated).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the title (required, at most 150 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description (at most 500 characters), or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the access mode: 1 View Only, 2 View And Download, 3 Link, 4 Online Form (phase DC3; no file and no link) (DocumentLimits).</summary>
        public byte AccessMode { get; set; }

        /// <summary>Gets or sets the link of a Link document (required there, null otherwise): a portal page starting with / or an address starting with https://, at most 500 characters.</summary>
        public string? LinkUrl { get; set; }

        /// <summary>Gets or sets the search keywords (at most 300 characters; searched, never shown), or null.</summary>
        public string? Keywords { get; set; }

        /// <summary>Gets or sets the tag text, for example "New" (at most 50 characters), or null.</summary>
        public string? TagText { get; set; }

        /// <summary>Gets or sets the last day the tag is shown, or null for no end (needs a tag text).</summary>
        public DateTime? TagDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the document is featured (at most 4 published featured documents per parish).</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the first day the document is shown to parishioners, or null for at once.</summary>
        public DateTime? PublishFrom { get; set; }

        /// <summary>Gets or sets the last day the document is shown to parishioners, or null for no end (not before PublishFrom).</summary>
        public DateTime? ExpireOn { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the description.</summary>
        public bool ShowDescription { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether parishioners see the file type.</summary>
        public bool ShowFileType { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether parishioners see the file size.</summary>
        public bool ShowFileSize { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether parishioners see the updated date.</summary>
        public bool ShowUpdatedDate { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether parishioners see the languages.</summary>
        public bool ShowLanguage { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether parishioners see who uploaded the document.</summary>
        public bool ShowUploadedBy { get; set; }

        /// <summary>Gets or sets a value indicating whether parishioners see the tag (until its tag date).</summary>
        public bool ShowTag { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the parishioners get a portal notification a few days before the due date (the tag date, which is then required; phase DC2).</summary>
        public bool RemindDue { get; set; }

        /// <summary>Gets or sets who sees the document (phase DC3): 1 All Parishioners (the default) or 2 Selected Families.</summary>
        public byte Audience { get; set; } = DocumentLimits.AudienceAllParishioners;

        /// <summary>Gets or sets the families of a Selected Families document (at least one, at most DocumentLimits.MaxAudienceFamilies, live families of the parish); ignored for All Parishioners.</summary>
        public List<int> FamilyIds { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the PDF files are pre-filled with the reader's own data (phase DC3; View Only or View And Download, PDF files with form fields only).</summary>
        public bool IsPersonalised { get; set; }

        /// <summary>Gets or sets the language of the file (dbo.Language.Id, an active language; required with a file).</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the file: at most 10 MB; PDF, JPG or PNG for View Only; PDF, DOCX, XLSX, DOC, XLS, JPG or PNG for View And Download; none for Link.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO to add a document of the parish: the shared fields and the status it starts with; the file is required unless it is a Link document. Bound
    /// from the multipart form of DocumentLibraryController.SaveDocument.
    /// </summary>
    public class DocumentDTO: DocumentBaseDTO
    {
        /// <summary>Gets or sets the status: 1 Draft (the default) or 2 Published.</summary>
        public byte Status { get; set; } = DocumentLimits.StatusDraft;

        /// <summary>Gets or sets a value indicating whether every parishioner gets a portal notification when the document is saved as Published and is live today (phase DC2).</summary>
        public bool NotifyParishioners { get; set; }
    }

    /// <summary>
    /// Input DTO to update a document of the parish: the shared fields and the identifier; a file with its language adds that language's file or replaces it
    /// (the replaced file is kept as history); the status is changed by SetDocumentStatus. Bound from the multipart form of DocumentLibraryController.UpdateDocument.
    /// </summary>
    public class DocumentUpdateDTO: DocumentBaseDTO
    {
        /// <summary>Gets or sets the identifier of the document to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to publish or unpublish a document. Bound from the JSON body of DocumentLibraryController.SetDocumentStatus.
    /// </summary>
    public class DocumentStatusDTO
    {
        /// <summary>Gets or sets the identifier of the document.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the new status: 1 Draft or 2 Published.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether every parishioner gets a portal notification when a draft is published and is live today (phase DC2).</summary>
        public bool NotifyParishioners { get; set; }
    }

    /// <summary>
    /// Query of the documents of the library: the shared paging, search (the title, description or keywords contain the text) and sort (updatedAt, the default,
    /// title, category, accessMode, status or publishFrom), and optional filters. Bound from the query string of DocumentLibraryController.GetLibraryDocuments.
    /// </summary>
    public class DocumentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the status filter (1 Draft, 2 Published), or null for both.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the access mode filter (1 View Only, 2 View And Download, 3 Link, 4 Online Form), or null for every mode.</summary>
        public byte? AccessMode { get; set; }

        /// <summary>Gets or sets the featured filter, or null for both.</summary>
        public bool? IsFeatured { get; set; }
    }

    /// <summary>
    /// Query of who previewed or downloaded one document (phase DC2, section 4.5): the shared paging, search (the user's first or last name contains the text)
    /// and sort (createdAt, the default, userName or activityType), the document and an optional activity filter. Bound from the query string of
    /// DocumentLibraryController.GetDocumentActivity.
    /// </summary>
    public class DocumentActivityQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the document (required).</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the activity filter: 1 Preview, 2 Download, or null for both.</summary>
        public byte? ActivityType { get; set; }
    }

    /// <summary>
    /// Query of the document activity report (phase DC2, section 10): the shared paging, search (the title contains the text) and sort (previews, the default,
    /// downloads, users, title, category or lastActivity), the period (both days included, at most DocumentLimits.ReportMaxDays) and an optional category.
    /// Bound from the query string of DocumentLibraryController.GetDocumentActivityReport.
    /// </summary>
    public class DocumentActivityReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the period (required).</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day of the period (required, on or after StartDate).</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Query of the published documents expiring in the next 30 days (phase DC2, section 10): the shared paging, search (the title contains the text) and
    /// sort (expireOn, the default, or title) and an optional category. Bound from the query string of DocumentLibraryController.GetExpiringDocuments.
    /// </summary>
    public class ExpiringDocumentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// The stored file the service sends with a save, after it checked the content and stored the file: the language, the client's name (kept for the download
    /// name only), the server's name, the extension and the media type taken from the content, and the size.
    /// </summary>
    public class DocumentFileSaveDTO
    {
        /// <summary>Gets or sets the language of the file.</summary>
        public int LanguageId { get; set; }

        /// <summary>Gets or sets the client's file name (without a path).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose (a GUID plus the extension).</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the extension, with its dot (.pdf, .docx, .xlsx, .doc, .xls, .jpg, .png).</summary>
        public string FileExtension { get; set; } = string.Empty;

        /// <summary>Gets or sets the media type the file is served with.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// Query of the families of the parish for the audience picker of a Selected Families document (phase DC3): the shared paging and search (the family code
    /// or name contains the text); the list is always by family name. Bound from the query string of DocumentLibraryController.GetDocumentFamilies.
    /// </summary>
    public class DocumentFamilyQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One row of a field map: the AcroForm field of the PDF and the data key (DocumentPersonalisationKeys) it is filled with.
    /// </summary>
    public class DocumentFieldMapRowDTO
    {
        /// <summary>Gets or sets the full name of a text field of the PDF (at most DocumentLimits.FieldNameMaxLength characters).</summary>
        public string FieldName { get; set; } = string.Empty;

        /// <summary>Gets or sets the data key, one of DocumentPersonalisationKeys.</summary>
        public string DataKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to save the field map of one current PDF file of a personalised document (phase DC3): the whole map of the file (an empty list clears it).
    /// Bound from the JSON body of DocumentLibraryController.SaveDocumentFieldMap.
    /// </summary>
    public class DocumentFieldMapDTO
    {
        /// <summary>Gets or sets the document.</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the current file of the document (Parish.DocumentFile.Id).</summary>
        public int FileId { get; set; }

        /// <summary>Gets or sets the rows (at most DocumentLimits.MaxMappedFields, one per field name).</summary>
        public List<DocumentFieldMapRowDTO> Fields { get; set; } = [];
    }
}
