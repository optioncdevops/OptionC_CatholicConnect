namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDocumentLibraryService: every method answers with the same configured ResultArgs and records its name, its argument and, for the
    /// file read and removal, the document.
    /// </summary>
    public sealed class FakeDocumentLibraryService: IDocumentLibraryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the file identifier for the file read and removal), or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the document received by the last file read or removal, or null for the other methods.</summary>
        public int? LastDocumentId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="documentId">The document of a file read or removal, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? documentId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastDocumentId = documentId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCategoriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCategoriesAsync(DocumentCategoryQueryDTO query)
        {
            return Record(nameof(GetCategoriesAsync), query);
        }

        /// <summary>Records GetCategoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCategoryAsync(int id)
        {
            return Record(nameof(GetCategoryAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records GetDocumentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentsAsync(DocumentQueryDTO query)
        {
            return Record(nameof(GetDocumentsAsync), query);
        }

        /// <summary>Records GetDocumentAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentAsync(int id)
        {
            return Record(nameof(GetDocumentAsync), id);
        }

        /// <summary>Records GetDocumentFileAsync.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentFileAsync(int documentId, int fileId)
        {
            return Record(nameof(GetDocumentFileAsync), fileId, documentId);
        }

        /// <summary>Records AddCategoryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCategoryAsync(DocumentCategoryDTO input)
        {
            return Record(nameof(AddCategoryAsync), input);
        }

        /// <summary>Records GetDocumentActivityAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentActivityAsync(DocumentActivityQueryDTO query)
        {
            return Record(nameof(GetDocumentActivityAsync), query);
        }

        /// <summary>Records GetPortalPagesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPortalPagesAsync()
        {
            return Record(nameof(GetPortalPagesAsync), null);
        }

        /// <summary>Records GetActivityReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivityReportAsync(DocumentActivityReportQueryDTO query)
        {
            return Record(nameof(GetActivityReportAsync), query);
        }

        /// <summary>Records GetExpiringDocumentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetExpiringDocumentsAsync(ExpiringDocumentQueryDTO query)
        {
            return Record(nameof(GetExpiringDocumentsAsync), query);
        }

        /// <summary>Records SendDueRemindersAsync.</summary>
        /// <param name="setting">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendDueRemindersAsync(DocumentReminderSetting setting)
        {
            return Record(nameof(SendDueRemindersAsync), setting);
        }

        /// <summary>Records AddDocumentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddDocumentAsync(DocumentDTO input)
        {
            return Record(nameof(AddDocumentAsync), input);
        }

        /// <summary>Records UpdateCategoryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCategoryAsync(DocumentCategoryUpdateDTO input)
        {
            return Record(nameof(UpdateCategoryAsync), input);
        }

        /// <summary>Records UpdateDocumentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDocumentAsync(DocumentUpdateDTO input)
        {
            return Record(nameof(UpdateDocumentAsync), input);
        }

        /// <summary>Records SetDocumentStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetDocumentStatusAsync(DocumentStatusDTO input)
        {
            return Record(nameof(SetDocumentStatusAsync), input);
        }

        /// <summary>Records DeleteCategoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCategoryAsync(int id)
        {
            return Record(nameof(DeleteCategoryAsync), id);
        }

        /// <summary>Records DeleteDocumentAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDocumentAsync(int id)
        {
            return Record(nameof(DeleteDocumentAsync), id);
        }

        /// <summary>Records RemoveDocumentFileAsync.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveDocumentFileAsync(int documentId, int fileId)
        {
            return Record(nameof(RemoveDocumentFileAsync), fileId, documentId);
        }

        /// <summary>Records GetFamiliesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamiliesAsync(DocumentFamilyQueryDTO query)
        {
            return Record(nameof(GetFamiliesAsync), query);
        }

        /// <summary>Records GetFormFieldsAsync.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormFieldsAsync(int documentId, int fileId)
        {
            return Record(nameof(GetFormFieldsAsync), fileId, documentId);
        }

        /// <summary>Records GetPersonalisationKeys.</summary>
        /// <returns>The configured answer.</returns>
        public ResultArgs GetPersonalisationKeys()
        {
            Calls.Add(nameof(GetPersonalisationKeys));
            LastArgument = null;
            LastDocumentId = null;
            return Answer;
        }

        /// <summary>Records SaveFieldMapAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveFieldMapAsync(DocumentFieldMapDTO input)
        {
            return Record(nameof(SaveFieldMapAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IDocumentCenterService: every method answers with the same configured ResultArgs and records its name, its argument and, for the
    /// preview and the download, the language.
    /// </summary>
    public sealed class FakeDocumentCenterService: IDocumentCenterService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the document for the preview and the download), or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the language received by the last preview or download, or null.</summary>
        public int? LastLanguageId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="languageId">The language of a preview or download, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? languageId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastLanguageId = languageId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync), null);
        }

        /// <summary>Records GetDocumentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentsAsync(CenterDocumentQueryDTO query)
        {
            return Record(nameof(GetDocumentsAsync), query);
        }

        /// <summary>Records PreviewDocumentAsync.</summary>
        /// <param name="documentId">The argument.</param>
        /// <param name="languageId">The language.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PreviewDocumentAsync(int documentId, int? languageId)
        {
            return Record(nameof(PreviewDocumentAsync), documentId, languageId);
        }

        /// <summary>Records DownloadDocumentAsync.</summary>
        /// <param name="documentId">The argument.</param>
        /// <param name="languageId">The language.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DownloadDocumentAsync(int documentId, int? languageId)
        {
            return Record(nameof(DownloadDocumentAsync), documentId, languageId);
        }

        /// <summary>Records GetMyDownloadsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyDownloadsAsync(MyDownloadQueryDTO query)
        {
            return Record(nameof(GetMyDownloadsAsync), query);
        }

        /// <summary>Records SaveDocumentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveDocumentAsync(CenterDocumentSaveDTO input)
        {
            return Record(nameof(SaveDocumentAsync), input);
        }

        /// <summary>Records UnsaveDocumentAsync.</summary>
        /// <param name="documentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UnsaveDocumentAsync(int documentId)
        {
            return Record(nameof(UnsaveDocumentAsync), documentId);
        }

        /// <summary>Records GetFormAsync.</summary>
        /// <param name="documentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormAsync(int documentId)
        {
            return Record(nameof(GetFormAsync), documentId);
        }

        /// <summary>Records GetMyFormSubmissionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyFormSubmissionsAsync(MyFormSubmissionQueryDTO query)
        {
            return Record(nameof(GetMyFormSubmissionsAsync), query);
        }

        /// <summary>Records SubmitFormAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SubmitFormAsync(CenterFormSubmitDTO input)
        {
            return Record(nameof(SubmitFormAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IDocumentFormService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeDocumentFormService: IDocumentFormService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetFormAsync.</summary>
        /// <param name="documentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormAsync(int documentId)
        {
            return Record(nameof(GetFormAsync), documentId);
        }

        /// <summary>Records GetSubmissionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSubmissionsAsync(DocumentFormSubmissionQueryDTO query)
        {
            return Record(nameof(GetSubmissionsAsync), query);
        }

        /// <summary>Records GetSubmissionAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSubmissionAsync(int id)
        {
            return Record(nameof(GetSubmissionAsync), id);
        }

        /// <summary>Records ExportSubmissionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportSubmissionsAsync(DocumentFormSubmissionQueryDTO query)
        {
            return Record(nameof(ExportSubmissionsAsync), query);
        }

        /// <summary>Records SaveFormAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveFormAsync(DocumentFormDTO input)
        {
            return Record(nameof(SaveFormAsync), input);
        }

        /// <summary>Records ReviewSubmissionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReviewSubmissionAsync(DocumentFormReviewDTO input)
        {
            return Record(nameof(ReviewSubmissionAsync), input);
        }
    }
}
