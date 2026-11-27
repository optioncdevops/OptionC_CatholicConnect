namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICircularRepository: answers with the values a test sets and records the right, the method and the argument it was asked for.
    /// </summary>
    public sealed class FakeCircularRepository: ICircularRepository
    {
        /// <summary>Gets or sets the access right answered by GetAccessRightAsync (1 Read/Write, 2 Read Only, 0 Deny).</summary>
        public int AccessRight { get; set; } = 1;

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<CircularListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the circular answered by GetByIdAsync.</summary>
        public CircularDetailResult? Item { get; set; }

        /// <summary>Gets or sets the options answered by GetOptionsAsync.</summary>
        public CircularOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the circulars answered by GetSupersedeOptionsAsync.</summary>
        public List<CircularSupersedeOptionResult> SupersedeOptions { get; set; } = [];

        /// <summary>Gets or sets the stored file answered by GetStoredFileAsync.</summary>
        public CircularStoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the report answered by GetReportAsync.</summary>
        public CircularAcknowledgmentReportResult? Report { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, set-status, acknowledge and delete methods.</summary>
        public CircularSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the add-file method.</summary>
        public CircularFileReplaceResult ReplaceOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the remove-file method.</summary>
        public CircularFileRemoveResult FileOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every data method throws (the right check does not).</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the data methods called, in order (the right check is not listed).</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last right check.</summary>
        public CircularPortal? ReceivedPortal { get; private set; }

        /// <summary>Gets the right received by the last data call.</summary>
        public bool ReceivedCanManage { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the portal and returns the configured right.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetAccessRightAsync(CircularPortal portal)
        {
            ReceivedPortal = portal;
            return Task.FromResult(AccessRight);
        }

        /// <summary>Records the call and returns the configured page.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CircularListResult>> GetListAsync(bool canManage, CircularQueryDTO query)
        {
            Record(nameof(GetListAsync), canManage, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the call and returns the configured circular.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured circular.</returns>
        public Task<CircularDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            Record(nameof(GetByIdAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Item);
        }

        /// <summary>Records the call and returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<CircularOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), false, null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the call and returns the configured supersede options.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured circulars.</returns>
        public Task<List<CircularSupersedeOptionResult>> GetSupersedeOptionsAsync(bool canManage, CircularSupersedeQueryDTO query)
        {
            Record(nameof(GetSupersedeOptionsAsync), canManage, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(SupersedeOptions);
        }

        /// <summary>Records the call and returns the configured stored file.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="key">The key.</param>
        /// <returns>The configured stored file.</returns>
        public Task<CircularStoredFileResult?> GetStoredFileAsync(bool canManage, CircularFileKeyDTO key)
        {
            Record(nameof(GetStoredFileAsync), canManage, key);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Records the call and returns the configured report.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured report.</returns>
        public Task<CircularAcknowledgmentReportResult?> GetReportAsync(bool canManage, CircularAcknowledgmentQueryDTO query)
        {
            Record(nameof(GetReportAsync), canManage, query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Report);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CircularSaveResult> AddAsync(bool canManage, CircularDTO input)
        {
            Record(nameof(AddAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured replace outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The configured replace outcome.</returns>
        public Task<CircularFileReplaceResult> AddFileAsync(bool canManage, CircularFileStoreDTO input)
        {
            Record(nameof(AddFileAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ReplaceOutcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The circular.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CircularSaveResult> AcknowledgeAsync(bool canManage, int id)
        {
            Record(nameof(AcknowledgeAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CircularSaveResult> UpdateAsync(bool canManage, CircularUpdateDTO input)
        {
            Record(nameof(UpdateAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="input">The circular and the status.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CircularSaveResult> SetStatusAsync(bool canManage, CircularStatusDTO input)
        {
            Record(nameof(SetStatusAsync), canManage, input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CircularSaveResult> DeleteAsync(bool canManage, int id)
        {
            Record(nameof(DeleteAsync), canManage, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured file outcome.</summary>
        /// <param name="canManage">The right.</param>
        /// <param name="key">The key.</param>
        /// <returns>The configured file outcome.</returns>
        public Task<CircularFileRemoveResult> RemoveFileAsync(bool canManage, CircularFileKeyDTO key)
        {
            Record(nameof(RemoveFileAsync), canManage, key);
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
