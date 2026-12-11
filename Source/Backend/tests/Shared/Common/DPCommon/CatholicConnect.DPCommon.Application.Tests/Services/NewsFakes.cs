namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of INewsRepository: answers with the values a test sets and records the right, the method and the argument it was asked for.
    /// </summary>
    public sealed class FakeNewsRepository: INewsRepository
    {
        /// <summary>Gets or sets the access right answered by GetAccessRightAsync (1 Read/Write, 2 Read Only).</summary>
        public int AccessRight { get; set; } = 1;

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<NewsListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the item answered by GetByIdAsync.</summary>
        public NewsDetailResult? Item { get; set; }

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public NewsOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the stored file answered by GetStoredFileAsync.</summary>
        public NewsStoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, delete and add-file methods.</summary>
        public NewsSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the set-banner method.</summary>
        public NewsBannerChangeResult BannerOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the remove-file method.</summary>
        public NewsFileRemoveResult FileOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the access right answered by GetEventAccessRightAsync (1 Read/Write, 2 Read Only).</summary>
        public int EventAccessRight { get; set; } = 1;

        /// <summary>Gets or sets the outcome answered by ConvertEventAsync.</summary>
        public NewsConversionResult ConversionOutcome { get; set; } = new() { Result = 1, NewsId = 40 };

        /// <summary>Gets or sets the files answered by GetSourceFilesAsync.</summary>
        public List<NewsSourceFileResult> SourceFiles { get; set; } = [];

        /// <summary>Gets or sets the result of AddFileAsync per call, in order; when empty (or used up) the configured Outcome is answered.</summary>
        public Queue<int> AddFileResults { get; } = new();

        /// <summary>Gets the stored files received by the set-banner and add-file methods, in order.</summary>
        public List<NewsFileStoreDTO> StoredFiles { get; } = [];

        /// <summary>Gets or sets a value indicating whether every data method throws (the right check does not).</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the data methods called, in order (the right check is not listed).</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last right check.</summary>
        public NewsPortal? ReceivedPortal { get; private set; }

        /// <summary>Gets the right received by the last data call.</summary>
        public bool ReceivedCanManage { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the file identifier received by the last file call.</summary>
        public int? ReceivedFileId { get; private set; }

        /// <summary>Records the portal and returns the configured right.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetAccessRightAsync(NewsPortal portal)
        {
            ReceivedPortal = portal;
            return Task.FromResult(AccessRight);
        }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<NewsListResult>> GetListAsync(bool canManage, NewsQueryDTO query)
        {
            Record(nameof(GetListAsync), canManage, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured item.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured item.</returns>
        public Task<NewsDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            Record(nameof(GetByIdAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Item);
        }

        /// <summary>Records the call and returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<NewsOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), false, null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the call and returns the configured stored file.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file, or null for the banner.</param>
        /// <returns>The configured stored file.</returns>
        public Task<NewsStoredFileResult?> GetStoredFileAsync(bool canManage, int newsId, int? fileId)
        {
            Record(nameof(GetStoredFileAsync), canManage, newsId);
            ReceivedFileId = fileId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsSaveResult> AddAsync(bool canManage, NewsDTO input)
        {
            Record(nameof(AddAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsSaveResult> AddFileAsync(bool canManage, NewsFileStoreDTO input)
        {
            Record(nameof(AddFileAsync), canManage, input);
            StoredFiles.Add(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddFileResults.Count > 0 ? new NewsSaveResult { Result = AddFileResults.Dequeue() } : Outcome);
        }

        /// <summary>Records the portal and returns the configured Events right.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetEventAccessRightAsync(NewsPortal portal)
        {
            ReceivedPortal = portal;
            return Task.FromResult(EventAccessRight);
        }

        /// <summary>Records the call and returns the configured source files.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="newsId">The converted item.</param>
        /// <returns>The configured files.</returns>
        public Task<List<NewsSourceFileResult>> GetSourceFilesAsync(bool canManage, int newsId)
        {
            Record(nameof(GetSourceFilesAsync), canManage, newsId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(SourceFiles);
        }

        /// <summary>Records the call and returns the configured conversion outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The event and the category.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsConversionResult> ConvertEventAsync(bool canManage, NewsConvertEventDTO input)
        {
            Record(nameof(ConvertEventAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ConversionOutcome);
        }

        /// <summary>Gets or sets the users answered by SendCategoryAlertAsync.</summary>
        public List<NewsAlertRecipientResult> AlertRecipients { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether SendCategoryAlertAsync throws.</summary>
        public bool AlertThrows { get; set; }

        /// <summary>Gets the news items SendCategoryAlertAsync was called for, in order (kept apart from the other calls).</summary>
        public List<int> AlertedNewsIds { get; } = [];

        /// <summary>Records the news item and returns the configured users, or throws.</summary>
        /// <param name="newsId">The news item.</param>
        /// <returns>The configured users.</returns>
        public Task<List<NewsAlertRecipientResult>> SendCategoryAlertAsync(int newsId)
        {
            AlertedNewsIds.Add(newsId);
            return AlertThrows ? throw new InvalidOperationException("test") : Task.FromResult(AlertRecipients);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsSaveResult> UpdateAsync(bool canManage, NewsUpdateDTO input)
        {
            Record(nameof(UpdateAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured banner outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The item and the stored banner.</param>
        /// <returns>The configured banner outcome.</returns>
        public Task<NewsBannerChangeResult> SetBannerAsync(bool canManage, NewsFileStoreDTO input)
        {
            Record(nameof(SetBannerAsync), canManage, input);
            StoredFiles.Add(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(BannerOutcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsSaveResult> DeleteAsync(bool canManage, int id)
        {
            Record(nameof(DeleteAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured file outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The configured file outcome.</returns>
        public Task<NewsFileRemoveResult> RemoveFileAsync(bool canManage, int newsId, int fileId)
        {
            Record(nameof(RemoveFileAsync), canManage, newsId);
            ReceivedFileId = fileId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }

        /// <summary>Records a data call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="canManage">The right.</param>
        /// <param name="argument">The argument.</param>
        public void Record(string name, bool canManage, object? argument)
        {
            Calls.Add(name);
            ReceivedCanManage = canManage;
            ReceivedArgument = argument;
        }
    }
}
