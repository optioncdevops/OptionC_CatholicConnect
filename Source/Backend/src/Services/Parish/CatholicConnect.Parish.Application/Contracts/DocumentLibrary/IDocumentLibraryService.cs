namespace CatholicConnect.Parish.Application.Contracts.DocumentLibrary
{
    /// <summary>
    /// Business logic of the Document Library of the Parish microservice (menu "Document Library", feature 320): the document categories and the documents of
    /// the signed-in user's parish with their files per language. Only the parish Admin and the Pastor change anything (decision D1); every answer is a ResultArgs.
    /// </summary>
    public interface IDocumentLibraryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the document categories of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the optional active filter.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentCategoryResult.</returns>
        Task<ResultArgs> GetCategoriesAsync(DocumentCategoryQueryDTO query);

        /// <summary>
        /// Returns one document category of the parish.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs containing the DocumentCategoryResult.</returns>
        Task<ResultArgs> GetCategoryAsync(int id);

        /// <summary>
        /// Returns the lists of the document form: the active categories, the languages, the access modes and the statuses.
        /// </summary>
        /// <returns>ResultArgs containing the DocumentLibraryOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns one page of the documents of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentListResult.</returns>
        Task<ResultArgs> GetDocumentsAsync(DocumentQueryDTO query);

        /// <summary>
        /// Returns one document of the parish with its current files and counts.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing the DocumentResult.</returns>
        Task<ResultArgs> GetDocumentAsync(int id);

        /// <summary>
        /// Returns one file (current or replaced) of a document of the parish, to show inline.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file row.</param>
        /// <returns>ResultArgs containing a FileDownloadResult without a file name.</returns>
        Task<ResultArgs> GetDocumentFileAsync(int documentId, int fileId);

        /// <summary>
        /// Returns one page of who previewed or downloaded a document of the parish.
        /// </summary>
        /// <param name="query">The document, the activity filter and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentActivityResult.</returns>
        Task<ResultArgs> GetDocumentActivityAsync(DocumentActivityQueryDTO query);

        /// <summary>
        /// Returns the portal pages a Link document may open.
        /// </summary>
        /// <returns>ResultArgs containing a list of DocumentPortalPageResult.</returns>
        Task<ResultArgs> GetPortalPagesAsync();

        /// <summary>
        /// Returns one page of the activity report of a period.
        /// </summary>
        /// <param name="query">The period, the category and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentActivityReportResult.</returns>
        Task<ResultArgs> GetActivityReportAsync(DocumentActivityReportQueryDTO query);

        /// <summary>
        /// Returns one page of the published documents that expire in the next 30 days.
        /// </summary>
        /// <param name="query">The category and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing a PagedResult of ExpiringDocumentResult.</returns>
        Task<ResultArgs> GetExpiringDocumentsAsync(ExpiringDocumentQueryDTO query);

        /// <summary>
        /// Returns one page of the live, active families of the parish for the audience picker of a Selected Families document (phase DC3).
        /// </summary>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing a PagedResult of DocumentFamilyPickResult.</returns>
        Task<ResultArgs> GetFamiliesAsync(DocumentFamilyQueryDTO query);

        /// <summary>
        /// Returns the AcroForm fields of one current PDF file of a document of the parish (phase DC3).
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing a list of PdfFormFieldResult.</returns>
        Task<ResultArgs> GetFormFieldsAsync(int documentId, int fileId);

        /// <summary>
        /// Returns the fixed catalog of the personalisation data keys (phase DC3).
        /// </summary>
        /// <returns>ResultArgs containing a list of DocumentPersonalisationKeyResult.</returns>
        ResultArgs GetPersonalisationKeys();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a document category.
        /// </summary>
        /// <param name="input">The category form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddCategoryAsync(DocumentCategoryDTO input);

        /// <summary>
        /// Checks and stores the file and adds a document.
        /// </summary>
        /// <param name="input">The document form with its file (none for a Link document).</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddDocumentAsync(DocumentDTO input);

        /// <summary>
        /// Sends the due-date reminders of one batch of documents (the background job; no user).
        /// </summary>
        /// <param name="setting">The DocumentReminder settings.</param>
        /// <returns>ResultArgs containing a DocumentReminderResult.</returns>
        Task<ResultArgs> SendDueRemindersAsync(DocumentReminderSetting setting);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a document category.
        /// </summary>
        /// <param name="input">The category form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCategoryAsync(DocumentCategoryUpdateDTO input);

        /// <summary>
        /// Updates a document, and checks, stores and adds or replaces the file of one language when one is sent.
        /// </summary>
        /// <param name="input">The document form with the identifier and the optional file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDocumentAsync(DocumentUpdateDTO input);

        /// <summary>
        /// Publishes or unpublishes a document.
        /// </summary>
        /// <param name="input">The document and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetDocumentStatusAsync(DocumentStatusDTO input);

        /// <summary>
        /// Saves the field map of one current PDF file of a personalised document of the parish (phase DC3).
        /// </summary>
        /// <param name="input">The document, the file and the rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveFieldMapAsync(DocumentFieldMapDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document category that holds no document.
        /// </summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCategoryAsync(int id);

        /// <summary>
        /// Deletes a document.
        /// </summary>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDocumentAsync(int id);

        /// <summary>
        /// Removes the current file of one language of a document.
        /// </summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The current file row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveDocumentFileAsync(int documentId, int fileId);

        #endregion DELETE Methods
    }
}
