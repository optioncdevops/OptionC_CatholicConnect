namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDocumentLibraryRepository: it answers configured values, records the methods called and the values received, and can throw.
    /// </summary>
    public sealed class FakeDocumentLibraryRepository: IDocumentLibraryRepository
    {
        /// <summary>Gets or sets the category page answered by GetCategoryListAsync.</summary>
        public PagedResult<DocumentCategoryResult> CategoryPage { get; set; } = new() { Items = [new DocumentCategoryResult { Id = 2, Name = "Parish Forms", IsActive = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the category answered by GetCategoryByIdAsync.</summary>
        public DocumentCategoryResult? Category { get; set; } = new() { Id = 2, Name = "Parish Forms", IsActive = true };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public DocumentLibraryOptionsResult Options { get; set; } = new() { Categories = [new LookupResult { Id = 2, Name = "Parish Forms" }] };

        /// <summary>Gets or sets the document page answered by GetDocumentListAsync.</summary>
        public PagedResult<DocumentListResult> DocumentPage { get; set; } = new() { Items = [new DocumentListResult { Id = 4, Title = "Baptism Form" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the document answered by GetDocumentByIdAsync.</summary>
        public DocumentResult? Document { get; set; } = new() { Id = 4, Title = "Baptism Form", Files = [new DocumentFileResult { Id = 9, LanguageId = 1, LanguageName = "English" }] };

        /// <summary>Gets or sets the file answered by GetDocumentFileAsync.</summary>
        public DocumentStoredFileResult? File { get; set; } = new() { StoredFileName = "stored.pdf", OriginalFileName = "baptism.pdf", ContentType = DocumentLimits.PdfContentType };

        /// <summary>Gets or sets the outcome of every change.</summary>
        public DocumentOutcomeResult Outcome { get; set; } = new() { Result = (int)DocumentSaveStatus.Done };

        /// <summary>Gets or sets the number of parishioners notified answered with the outcome of an add or a status change.</summary>
        public int NotifiedCount { get; set; }

        /// <summary>Gets or sets the who-viewed page answered by GetActivityListAsync (null: the document is not of the parish).</summary>
        public PagedResult<DocumentActivityResult>? ActivityPage { get; set; } = new() { Items = [new DocumentActivityResult { Id = 7, UserId = 5, UserName = "Anna Smith", ActivityType = DocumentLimits.ActivityPreview }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the pages answered by GetPortalPagesAsync.</summary>
        public List<DocumentPortalPageResult> PortalPages { get; set; } = [new DocumentPortalPageResult { Id = 3, Title = "Events", RoutePath = "/events" }];

        /// <summary>Gets or sets the report page answered by GetActivityReportAsync.</summary>
        public PagedResult<DocumentActivityReportResult> ReportPage { get; set; } = new() { Items = [new DocumentActivityReportResult { Id = 4, Title = "Baptism Form", PreviewCount = 3 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the expiring page answered by GetExpiringAsync.</summary>
        public PagedResult<ExpiringDocumentResult> ExpiringPage { get; set; } = new() { Items = [new ExpiringDocumentResult { Id = 4, Title = "Baptism Form", DaysLeft = 5 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the counts answered by SendDueRemindersAsync.</summary>
        public DocumentReminderResult Reminders { get; set; } = new() { Documents = 2, Notifications = 30 };

        /// <summary>Gets the notification title received by the last add, status change or reminder round.</summary>
        public string? ReceivedTitle { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored file received by the last document add or update.</summary>
        public DocumentFileSaveDTO? ReceivedFile { get; private set; }

        /// <summary>Records a call and throws when asked.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Answers the category page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DocumentCategoryResult>> GetCategoryListAsync(DocumentCategoryQueryDTO query)
        {
            Record(nameof(GetCategoryListAsync), query);
            return Task.FromResult(CategoryPage);
        }

        /// <summary>Answers the category.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The category.</returns>
        public Task<DocumentCategoryResult?> GetCategoryByIdAsync(int id)
        {
            Record(nameof(GetCategoryByIdAsync), id);
            return Task.FromResult(Category);
        }

        /// <summary>Answers the lists.</summary>
        /// <returns>The lists.</returns>
        public Task<DocumentLibraryOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), null);
            return Task.FromResult(Options);
        }

        /// <summary>Answers the document page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DocumentListResult>> GetDocumentListAsync(DocumentQueryDTO query)
        {
            Record(nameof(GetDocumentListAsync), query);
            return Task.FromResult(DocumentPage);
        }

        /// <summary>Answers the document.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The document.</returns>
        public Task<DocumentResult?> GetDocumentByIdAsync(int id)
        {
            Record(nameof(GetDocumentByIdAsync), id);
            return Task.FromResult(Document);
        }

        /// <summary>Answers the stored file.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The file.</returns>
        public Task<DocumentStoredFileResult?> GetDocumentFileAsync(int documentId, int fileId)
        {
            Record(nameof(GetDocumentFileAsync), fileId);
            return Task.FromResult(File);
        }

        /// <summary>Answers the who-viewed page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page, or null.</returns>
        public Task<PagedResult<DocumentActivityResult>?> GetActivityListAsync(DocumentActivityQueryDTO query)
        {
            Record(nameof(GetActivityListAsync), query);
            return Task.FromResult(ActivityPage);
        }

        /// <summary>Answers the portal pages.</summary>
        /// <returns>The pages.</returns>
        public Task<List<DocumentPortalPageResult>> GetPortalPagesAsync()
        {
            Record(nameof(GetPortalPagesAsync), null);
            return Task.FromResult(PortalPages);
        }

        /// <summary>Answers the report page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DocumentActivityReportResult>> GetActivityReportAsync(DocumentActivityReportQueryDTO query)
        {
            Record(nameof(GetActivityReportAsync), query);
            return Task.FromResult(ReportPage);
        }

        /// <summary>Answers the expiring page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<ExpiringDocumentResult>> GetExpiringAsync(ExpiringDocumentQueryDTO query)
        {
            Record(nameof(GetExpiringAsync), query);
            return Task.FromResult(ExpiringPage);
        }

        /// <summary>Answers the reminder counts.</summary>
        /// <param name="daysBefore">The days before the due date.</param>
        /// <param name="batchSize">The batch size.</param>
        /// <param name="title">The notification title.</param>
        /// <returns>The counts.</returns>
        public Task<DocumentReminderResult> SendDueRemindersAsync(int daysBefore, int batchSize, string title)
        {
            ReceivedTitle = title;
            Record(nameof(SendDueRemindersAsync), batchSize);
            return Task.FromResult(Reminders);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The category.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> AddCategoryAsync(DocumentCategoryDTO input)
        {
            Record(nameof(AddCategoryAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The document.</param>
        /// <param name="file">The stored file, or null.</param>
        /// <param name="notifyTitle">The notification title.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentPublishOutcomeResult> AddDocumentAsync(DocumentDTO input, DocumentFileSaveDTO? file, string notifyTitle)
        {
            ReceivedFile = file;
            ReceivedTitle = notifyTitle;
            Record(nameof(AddDocumentAsync), input);
            return Task.FromResult(new DocumentPublishOutcomeResult { Result = Outcome.Result, NotifiedCount = NotifiedCount });
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The category.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> UpdateCategoryAsync(DocumentCategoryUpdateDTO input)
        {
            Record(nameof(UpdateCategoryAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The document.</param>
        /// <param name="file">The stored file, or null.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> UpdateDocumentAsync(DocumentUpdateDTO input, DocumentFileSaveDTO? file)
        {
            ReceivedFile = file;
            Record(nameof(UpdateDocumentAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The status.</param>
        /// <param name="notifyTitle">The notification title.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentPublishOutcomeResult> SetStatusAsync(DocumentStatusDTO input, string notifyTitle)
        {
            ReceivedTitle = notifyTitle;
            Record(nameof(SetStatusAsync), input);
            return Task.FromResult(new DocumentPublishOutcomeResult { Result = Outcome.Result, NotifiedCount = NotifiedCount });
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> DeleteCategoryAsync(int id)
        {
            Record(nameof(DeleteCategoryAsync), id);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> DeleteDocumentAsync(int id)
        {
            Record(nameof(DeleteDocumentAsync), id);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> RemoveFileAsync(int documentId, int fileId)
        {
            Record(nameof(RemoveFileAsync), fileId);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IDocumentCenterRepository: it answers configured values, records the methods called, the activity recorded, and can throw.
    /// </summary>
    public sealed class FakeDocumentCenterRepository: IDocumentCenterRepository
    {
        /// <summary>Gets or sets the overview answered by GetSummaryAsync.</summary>
        public DocumentCenterSummaryResult Summary { get; set; } = new() { Categories = [new CenterCategoryResult { Id = 2, Name = "Parish Forms", DocumentCount = 3 }] };

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public CenterDocumentPageResult Page { get; set; } = new() { Items = [new CenterDocumentResult { Id = 4, Title = "Baptism Form" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the page answered by GetMyDownloadsAsync.</summary>
        public PagedResult<MyDownloadResult> Downloads { get; set; } = new() { Items = [new MyDownloadResult { ActivityId = 12, Id = 4, Title = "Baptism Form", CanDownloadAgain = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the Result answered by SaveAsync and UnsaveAsync.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets the document received by the last save or unsave.</summary>
        public int ReceivedDocumentId { get; private set; }

        /// <summary>Gets or sets the file answered by GetFileAsync.</summary>
        public CenterDocumentFileResult? File { get; set; } = new() { Result = (int)DocumentFileAccess.Allowed, DocumentId = 4, FileId = 9, StoredFileName = "stored.pdf", OriginalFileName = "baptism.pdf", ContentType = DocumentLimits.PdfContentType };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the language received by the last file read.</summary>
        public int? ReceivedLanguageId { get; private set; }

        /// <summary>Gets the activity types received by the file reads and the recordings, in order.</summary>
        public List<byte> ActivityTypes { get; } = [];

        /// <summary>Records a call and throws when asked.</summary>
        /// <param name="name">The method name.</param>
        public void Record(string name)
        {
            Calls.Add(name);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Answers the overview.</summary>
        /// <returns>The overview.</returns>
        public Task<DocumentCenterSummaryResult> GetSummaryAsync()
        {
            Record(nameof(GetSummaryAsync));
            return Task.FromResult(Summary);
        }

        /// <summary>Answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<CenterDocumentPageResult> GetListAsync(CenterDocumentQueryDTO query)
        {
            Record(nameof(GetListAsync));
            return Task.FromResult(Page);
        }

        /// <summary>Answers the downloads page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MyDownloadResult>> GetMyDownloadsAsync(MyDownloadQueryDTO query)
        {
            Record(nameof(GetMyDownloadsAsync));
            return Task.FromResult(Downloads);
        }

        /// <summary>Answers the save outcome.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> SaveAsync(int documentId)
        {
            ReceivedDocumentId = documentId;
            Record(nameof(SaveAsync));
            return Task.FromResult(new DocumentOutcomeResult { Result = SaveResult });
        }

        /// <summary>Answers the unsave outcome.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> UnsaveAsync(int documentId)
        {
            ReceivedDocumentId = documentId;
            Record(nameof(UnsaveAsync));
            return Task.FromResult(new DocumentOutcomeResult { Result = SaveResult });
        }

        /// <summary>Answers the file.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language, or null.</param>
        /// <param name="activityType">The activity type.</param>
        /// <returns>The file.</returns>
        public Task<CenterDocumentFileResult?> GetFileAsync(int documentId, int? languageId, byte activityType)
        {
            ReceivedLanguageId = languageId;
            ActivityTypes.Add(activityType);
            Record(nameof(GetFileAsync));
            return Task.FromResult(File);
        }

        /// <summary>Records the activity.</summary>
        /// <param name="file">The file.</param>
        /// <param name="activityType">The activity type.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> RecordActivityAsync(CenterDocumentFileResult file, byte activityType)
        {
            ActivityTypes.Add(activityType);
            Record(nameof(RecordActivityAsync));
            return Task.FromResult(new DocumentOutcomeResult { Result = 1 });
        }
    }
}
