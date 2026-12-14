namespace CatholicConnect.Parish.Infrastructure.Interfaces.DocumentLibrary
{
    /// <summary>
    /// Data access of the Document Library of the Parish microservice: the document categories (Parish.usp_DocumentCategory_Manage) and the documents with their
    /// files per language (Parish.usp_Document_Manage). Every call is scoped to the signed-in user's parish; only Result DTOs leave this layer.
    /// </summary>
    public interface IDocumentLibraryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the document categories of the parish with their document counts.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the optional active filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DocumentCategoryResult>> GetCategoryListAsync(DocumentCategoryQueryDTO query);

        /// <summary>
        /// Reads one live document category of the parish.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category, or null.</returns>
        Task<DocumentCategoryResult?> GetCategoryByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the document form: the active categories, the active languages, the access modes and the statuses.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<DocumentLibraryOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads one page of the documents of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DocumentListResult>> GetDocumentListAsync(DocumentQueryDTO query);

        /// <summary>
        /// Reads one live document of the parish with its current files and counts.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document, or null.</returns>
        Task<DocumentResult?> GetDocumentByIdAsync(int id);

        /// <summary>
        /// Reads the stored file of one file row (current or replaced) of a live document of the parish.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file row.</param>
        /// <returns>The stored file, or null.</returns>
        Task<DocumentStoredFileResult?> GetDocumentFileAsync(int documentId, int fileId);

        /// <summary>
        /// Reads one page of who previewed or downloaded a live document of the parish.
        /// </summary>
        /// <param name="query">The document, the activity filter and the paging, search and sort values.</param>
        /// <returns>The page and the total count, or null when the document is not a live document of the parish.</returns>
        Task<PagedResult<DocumentActivityResult>?> GetActivityListAsync(DocumentActivityQueryDTO query);

        /// <summary>
        /// Reads the portal pages a Link document may open: the menu pages every parishioner (the Member role) can open in the parish.
        /// </summary>
        /// <returns>The pages, by title.</returns>
        Task<List<DocumentPortalPageResult>> GetPortalPagesAsync();

        /// <summary>
        /// Reads one page of the activity report of a period: per document the previews, downloads and distinct users.
        /// </summary>
        /// <param name="query">The period, the category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DocumentActivityReportResult>> GetActivityReportAsync(DocumentActivityReportQueryDTO query);

        /// <summary>
        /// Reads one page of the published documents of the parish that expire in the next 30 days.
        /// </summary>
        /// <param name="query">The category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ExpiringDocumentResult>> GetExpiringAsync(ExpiringDocumentQueryDTO query);

        /// <summary>
        /// Reads one page of the live, active families of the parish for the audience picker (phase DC3).
        /// </summary>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DocumentFamilyPickResult>> GetFamiliesAsync(DocumentFamilyQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a document category to the parish.
        /// </summary>
        /// <param name="input">The category form.</param>
        /// <returns>The outcome: the new identifier, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> AddCategoryAsync(DocumentCategoryDTO input);

        /// <summary>
        /// Adds a document to the parish with its first stored file (none for a Link document).
        /// </summary>
        /// <param name="input">The document form.</param>
        /// <param name="file">The stored file, or null.</param>
        /// <param name="notifyTitle">The title of the publish notification (sent only when the form asks for it and the document is published and live).</param>
        /// <returns>The outcome: the new identifier, or a DocumentSaveStatus, and the number of parishioners notified.</returns>
        Task<DocumentPublishOutcomeResult> AddDocumentAsync(DocumentDTO input, DocumentFileSaveDTO? file, string notifyTitle);

        /// <summary>
        /// Sends the due-date reminders of one batch of documents of every parish (the background job; no user).
        /// </summary>
        /// <param name="daysBefore">The days before the due date the reminder is sent.</param>
        /// <param name="batchSize">The most documents of the call.</param>
        /// <param name="title">The title of the notification.</param>
        /// <returns>The documents reminded and the notifications written.</returns>
        Task<DocumentReminderResult> SendDueRemindersAsync(int daysBefore, int batchSize, string title);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a document category of the parish.
        /// </summary>
        /// <param name="input">The category form with the identifier.</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> UpdateCategoryAsync(DocumentCategoryUpdateDTO input);

        /// <summary>
        /// Updates a document of the parish, and adds or replaces the file of one language when a stored file is sent.
        /// </summary>
        /// <param name="input">The document form with the identifier.</param>
        /// <param name="file">The new stored file, or null.</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> UpdateDocumentAsync(DocumentUpdateDTO input, DocumentFileSaveDTO? file);

        /// <summary>
        /// Publishes or unpublishes a document of the parish.
        /// </summary>
        /// <param name="input">The document, the new status and the notify flag.</param>
        /// <param name="notifyTitle">The title of the publish notification (sent only when asked for and a draft becomes published and live).</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus, and the number of parishioners notified.</returns>
        Task<DocumentPublishOutcomeResult> SetStatusAsync(DocumentStatusDTO input, string notifyTitle);

        /// <summary>
        /// Replaces the field map of one current PDF file of a personalised document of the parish (phase DC3).
        /// </summary>
        /// <param name="input">The document, the file and the rows.</param>
        /// <returns>The outcome: 1, 0 or -10.</returns>
        Task<DocumentOutcomeResult> SaveFieldMapAsync(DocumentFieldMapDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a document category of the parish that holds no document.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> DeleteCategoryAsync(int id);

        /// <summary>
        /// Deletes (soft delete) a document of the parish; its files are kept.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> DeleteDocumentAsync(int id);

        /// <summary>
        /// Removes the current file of one language of a document of the parish (the row becomes history; the stored file is kept).
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The current file row.</param>
        /// <returns>The outcome: 1, or a DocumentSaveStatus.</returns>
        Task<DocumentOutcomeResult> RemoveFileAsync(int documentId, int fileId);

        #endregion DELETE Methods
    }
}
