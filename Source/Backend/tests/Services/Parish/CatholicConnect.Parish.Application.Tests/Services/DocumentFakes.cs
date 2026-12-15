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

        /// <summary>Gets or sets the family page answered by GetFamiliesAsync (phase DC3).</summary>
        public PagedResult<DocumentFamilyPickResult> Families { get; set; } = new() { Items = [new DocumentFamilyPickResult { Id = 5, Code = "F005", Name = "Smith", HeadName = "John Smith", MemberCount = 4 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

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

        /// <summary>Answers the family page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DocumentFamilyPickResult>> GetFamiliesAsync(DocumentFamilyQueryDTO query)
        {
            Record(nameof(GetFamiliesAsync), query);
            return Task.FromResult(Families);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The field map.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> SaveFieldMapAsync(DocumentFieldMapDTO input)
        {
            Record(nameof(SaveFieldMapAsync), input);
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
        public CenterDocumentFileResult? File { get; set; } = new() { Result = (int)DocumentFileAccess.Allowed, DocumentId = 4, FileId = 9, StoredFileName = "stored.pdf", OriginalFileName = "baptism.pdf", ContentType = DocumentLimits.PdfContentType, AccessMode = DocumentLimits.AccessModeViewAndDownload };

        /// <summary>Gets or sets the form answered by GetFormAsync (phase DC3).</summary>
        public CenterFormResult? Form { get; set; } = new()
        {
            Id = 6,
            Title = "Volunteer Sign-Up",
            Fields =
            [
                new DocumentFormFieldBaseResult { Id = 1, Label = "Full Name", FieldType = DocumentFormLimits.FieldText, IsRequired = true },
                new DocumentFormFieldBaseResult { Id = 2, Label = "Ministries", FieldType = DocumentFormLimits.FieldMultipleChoice, OptionsJson = "[\"Choir\",\"Ushers\"]" }
            ]
        };

        /// <summary>Gets or sets the page answered by GetMyFormSubmissionsAsync (phase DC3).</summary>
        public PagedResult<MyFormSubmissionResult> MySubmissions { get; set; } = new() { Items = [new MyFormSubmissionResult { Id = 3, DocumentId = 6, Title = "Volunteer Sign-Up", Status = DocumentFormLimits.StatusNew }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the personalisation answered by GetPersonalisationAsync (phase DC3).</summary>
        public DocumentPersonalisationResult? Personalisation { get; set; }

        /// <summary>Gets or sets the outcome answered by SubmitFormAsync (phase DC3).</summary>
        public CenterFormSubmitResult SubmitOutcome { get; set; } = new() { Result = 1, SubmissionId = 31, NotifiedCount = 2 };

        /// <summary>Gets the answers received by the last submission.</summary>
        public List<DocumentFormAnswerRowDTO> ReceivedAnswers { get; } = [];

        /// <summary>Gets the notification title received by the last submission.</summary>
        public string? ReceivedTitle { get; private set; }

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

        /// <summary>Answers the form.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The form.</returns>
        public Task<CenterFormResult?> GetFormAsync(int documentId)
        {
            ReceivedDocumentId = documentId;
            Record(nameof(GetFormAsync));
            return Task.FromResult(Form);
        }

        /// <summary>Answers the submissions page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MyFormSubmissionResult>> GetMyFormSubmissionsAsync(MyFormSubmissionQueryDTO query)
        {
            Record(nameof(GetMyFormSubmissionsAsync));
            return Task.FromResult(MySubmissions);
        }

        /// <summary>Answers the personalisation.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The field map and the data.</returns>
        public Task<DocumentPersonalisationResult?> GetPersonalisationAsync(int documentId, int fileId)
        {
            Record(nameof(GetPersonalisationAsync));
            return Task.FromResult(Personalisation);
        }

        /// <summary>Answers the submission outcome and keeps the answers and the title.</summary>
        /// <param name="documentId">The document.</param>
        /// <param name="answers">The answers.</param>
        /// <param name="notifyTitle">The notification title.</param>
        /// <returns>The outcome.</returns>
        public Task<CenterFormSubmitResult> SubmitFormAsync(int documentId, IReadOnlyList<DocumentFormAnswerRowDTO> answers, string notifyTitle)
        {
            ReceivedDocumentId = documentId;
            ReceivedAnswers.Clear();
            ReceivedAnswers.AddRange(answers);
            ReceivedTitle = notifyTitle;
            Record(nameof(SubmitFormAsync));
            return Task.FromResult(SubmitOutcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IDocumentFormRepository (phase DC3): it answers configured values, records the methods called and the last argument, and can throw.
    /// </summary>
    public sealed class FakeDocumentFormRepository: IDocumentFormRepository
    {
        /// <summary>Gets or sets the form answered by GetFormAsync.</summary>
        public DocumentFormResult? Form { get; set; } = new()
        {
            Id = 6,
            Title = "Volunteer Sign-Up",
            Status = DocumentLimits.StatusDraft,
            Fields = [new DocumentFormFieldResult { Id = 1, Label = "Ministries", FieldType = DocumentFormLimits.FieldSingleChoice, OptionsJson = "[\"Choir\",\"Ushers\"]", IsActive = true }]
        };

        /// <summary>Gets or sets the page answered by GetSubmissionListAsync (null: not a form of the parish).</summary>
        public PagedResult<DocumentFormSubmissionListResult>? Page { get; set; } = new() { Items = [new DocumentFormSubmissionListResult { Id = 3, UserId = 5, UserName = "Anna Smith", Status = DocumentFormLimits.StatusNew }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the submission answered by GetSubmissionAsync.</summary>
        public DocumentFormSubmissionResult? Submission { get; set; } = new() { Id = 3, DocumentId = 6, DocumentTitle = "Volunteer Sign-Up", UserName = "Anna Smith", Status = DocumentFormLimits.StatusNew };

        /// <summary>Gets or sets the export answered by GetExportAsync.</summary>
        public DocumentFormExportResult? Export { get; set; } = new()
        {
            Id = 6,
            Title = "Volunteer Sign-Up",
            Columns = [new DocumentFormColumnResult { Id = 1, Label = "Full Name", FieldType = DocumentFormLimits.FieldText }, new DocumentFormColumnResult { Id = 2, Label = "Ministries", FieldType = DocumentFormLimits.FieldMultipleChoice }],
            Rows = [new DocumentFormSubmissionListResult { Id = 3, UserName = "Anna Smith", FamilyName = "Smith", FamilyCode = "F005", SubmittedAt = new DateTime(2026, 12, 1), Status = DocumentFormLimits.StatusNew }],
            TotalCount = 1,
            Answers = [new DocumentFormAnswerCellResult { SubmissionId = 3, FieldId = 1, Value = "Anna Smith" }, new DocumentFormAnswerCellResult { SubmissionId = 3, FieldId = 2, Value = "[\"Choir\",\"Ushers\"]" }]
        };

        /// <summary>Gets or sets the outcome of every change.</summary>
        public DocumentOutcomeResult Outcome { get; set; } = new() { Result = (int)DocumentFormStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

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

        /// <summary>Answers the form.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The form.</returns>
        public Task<DocumentFormResult?> GetFormAsync(int documentId)
        {
            Record(nameof(GetFormAsync), documentId);
            return Task.FromResult(Form);
        }

        /// <summary>Answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page, or null.</returns>
        public Task<PagedResult<DocumentFormSubmissionListResult>?> GetSubmissionListAsync(DocumentFormSubmissionQueryDTO query)
        {
            Record(nameof(GetSubmissionListAsync), query);
            return Task.FromResult(Page);
        }

        /// <summary>Answers the submission.</summary>
        /// <param name="id">The submission.</param>
        /// <returns>The submission.</returns>
        public Task<DocumentFormSubmissionResult?> GetSubmissionAsync(int id)
        {
            Record(nameof(GetSubmissionAsync), id);
            return Task.FromResult(Submission);
        }

        /// <summary>Answers the export.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The export.</returns>
        public Task<DocumentFormExportResult?> GetExportAsync(DocumentFormSubmissionQueryDTO query)
        {
            Record(nameof(GetExportAsync), query);
            return Task.FromResult(Export);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The fields.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> SaveFieldsAsync(DocumentFormDTO input)
        {
            Record(nameof(SaveFieldsAsync), input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="id">The submission.</param>
        /// <returns>The outcome.</returns>
        public Task<DocumentOutcomeResult> ReviewAsync(int id)
        {
            Record(nameof(ReviewAsync), id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IPdfFormFiller (phase DC3): it answers the configured fields, returns marked bytes from Fill with the values it received, and can
    /// throw on either call.
    /// </summary>
    public sealed class FakePdfFormFiller: IPdfFormFiller
    {
        /// <summary>Gets the bytes Fill answers.</summary>
        public static byte[] Filled { get; } = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x46];

        /// <summary>Gets or sets the fields ReadFields answers.</summary>
        public List<PdfFormFieldResult> Fields { get; set; } =
        [
            new PdfFormFieldResult { Name = "first_name", FieldType = DocumentLimits.PdfFieldText, IsFillable = true },
            new PdfFormFieldResult { Name = "agree", FieldType = DocumentLimits.PdfFieldCheckBox }
        ];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of ReadFields calls.</summary>
        public int ReadCalls { get; private set; }

        /// <summary>Gets the values received by the last Fill, or null when Fill was not called.</summary>
        public IReadOnlyDictionary<string, string>? ReceivedValues { get; private set; }

        /// <summary>Answers the configured fields.</summary>
        /// <param name="pdf">The PDF bytes.</param>
        /// <returns>The fields.</returns>
        public IReadOnlyList<PdfFormFieldResult> ReadFields(byte[] pdf)
        {
            ReadCalls++;
            return Throws ? throw new InvalidOperationException("test") : Fields;
        }

        /// <summary>Keeps the values and answers the marked bytes.</summary>
        /// <param name="pdf">The PDF bytes.</param>
        /// <param name="values">The values.</param>
        /// <returns>The marked bytes.</returns>
        public byte[] Fill(byte[] pdf, IReadOnlyDictionary<string, string> values)
        {
            ReceivedValues = values;
            return Throws ? throw new InvalidOperationException("test") : Filled;
        }
    }

    /// <summary>
    /// Hand-written fake of IPdfWatermarker (phase DC4): it keeps what it received and answers marked bytes, or throws.
    /// </summary>
    public sealed class FakePdfWatermarker: IPdfWatermarker
    {
        /// <summary>Gets the bytes Watermark answers.</summary>
        public static byte[] Watermarked { get; } = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x57];

        /// <summary>Gets or sets a value indicating whether Watermark throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of Watermark calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the content received by the last call, or null.</summary>
        public byte[]? ReceivedContent { get; private set; }

        /// <summary>Gets the media type received by the last call, or null.</summary>
        public string? ReceivedContentType { get; private set; }

        /// <summary>Gets the watermark received by the last call, or null.</summary>
        public DocumentWatermarkDTO? ReceivedWatermark { get; private set; }

        /// <summary>Keeps the arguments and answers the marked bytes, or throws.</summary>
        /// <param name="content">The file.</param>
        /// <param name="contentType">The media type.</param>
        /// <param name="watermark">The watermark.</param>
        /// <returns>The marked bytes.</returns>
        public byte[] Watermark(byte[] content, string contentType, DocumentWatermarkDTO watermark)
        {
            Calls++;
            (ReceivedContent, ReceivedContentType, ReceivedWatermark) = (content, contentType, watermark);
            return Throws ? throw new InvalidOperationException("test") : Watermarked;
        }
    }
}
