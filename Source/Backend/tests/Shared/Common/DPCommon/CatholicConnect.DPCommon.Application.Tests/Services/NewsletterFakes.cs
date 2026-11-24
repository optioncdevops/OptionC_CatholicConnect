namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of INewsletterRepository: answers with the values a test sets and records the right, the method and the argument it was asked for.
    /// </summary>
    public sealed class FakeNewsletterRepository: INewsletterRepository
    {
        /// <summary>Gets or sets the access right answered by GetAccessRightAsync (1 Read/Write, 2 Read Only, 0 Deny).</summary>
        public int AccessRight { get; set; } = 1;

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<NewsletterListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the newsletter answered by GetByIdAsync.</summary>
        public NewsletterDetailResult? Item { get; set; }

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public NewsletterOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the stored file answered by GetStoredFileAsync.</summary>
        public NewsletterStoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, set-current and delete methods.</summary>
        public NewsletterSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the add-file and set-cover methods.</summary>
        public NewsletterFileReplaceResult ReplaceOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the remove-file method.</summary>
        public NewsletterFileRemoveResult FileOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every data method throws (the right check does not).</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the data methods called, in order (the right check is not listed).</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last right check.</summary>
        public NewsletterPortal? ReceivedPortal { get; private set; }

        /// <summary>Gets the right received by the last data call.</summary>
        public bool ReceivedCanManage { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the file kind received by the last file read (null: the cover).</summary>
        public NewsletterFileKind? ReceivedKind { get; private set; }

        /// <summary>Records the portal and returns the configured right.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetAccessRightAsync(NewsletterPortal portal)
        {
            ReceivedPortal = portal;
            return Task.FromResult(AccessRight);
        }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<NewsletterListResult>> GetListAsync(bool canManage, NewsletterQueryDTO query)
        {
            Record(nameof(GetListAsync), canManage, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured newsletter.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured newsletter.</returns>
        public Task<NewsletterDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            Record(nameof(GetByIdAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Item);
        }

        /// <summary>Records the call and returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<NewsletterOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), false, null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the call and returns the configured stored file.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <param name="kind">The kind, or null for the cover.</param>
        /// <returns>The configured stored file.</returns>
        public Task<NewsletterStoredFileResult?> GetStoredFileAsync(bool canManage, int newsletterId, NewsletterFileKind? kind)
        {
            Record(nameof(GetStoredFileAsync), canManage, newsletterId);
            ReceivedKind = kind;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> AddAsync(bool canManage, NewsletterDTO input)
        {
            Record(nameof(AddAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured replace outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The configured replace outcome.</returns>
        public Task<NewsletterFileReplaceResult> AddFileAsync(bool canManage, NewsletterFileStoreDTO input)
        {
            Record(nameof(AddFileAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ReplaceOutcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> UpdateAsync(bool canManage, NewsletterUpdateDTO input)
        {
            Record(nameof(UpdateAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured replace outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The newsletter and the stored cover.</param>
        /// <returns>The configured replace outcome.</returns>
        public Task<NewsletterFileReplaceResult> SetCoverAsync(bool canManage, NewsletterFileStoreDTO input)
        {
            Record(nameof(SetCoverAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ReplaceOutcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> SetCurrentAsync(bool canManage, NewsletterCurrentDTO input)
        {
            Record(nameof(SetCurrentAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<NewsletterSaveResult> DeleteAsync(bool canManage, int id)
        {
            Record(nameof(DeleteAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured file outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The configured file outcome.</returns>
        public Task<NewsletterFileRemoveResult> RemoveFileAsync(bool canManage, int newsletterId)
        {
            Record(nameof(RemoveFileAsync), canManage, newsletterId);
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
