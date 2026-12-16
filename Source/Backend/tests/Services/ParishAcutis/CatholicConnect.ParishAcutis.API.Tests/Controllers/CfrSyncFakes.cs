namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICfrSyncService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCfrSyncService: ICfrSyncService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the kind received by the last call.</summary>
        public CfrSyncKind? LastKind { get; private set; }

        /// <summary>Gets the cancellation token received by the last RunCfrSyncAsync or RetryCfrSyncRowAsync call.</summary>
        public CancellationToken LastToken { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="kind">The kind received, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null, CfrSyncKind? kind = null)
        {
            LastKind = kind;
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCfrSyncStatusAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncStatusAsync(CfrSyncKind kind)
        {
            return Record(nameof(GetCfrSyncStatusAsync), null, kind);
        }

        /// <summary>Records GetCfrSyncListAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query)
        {
            return Record(nameof(GetCfrSyncListAsync), query, kind);
        }

        /// <summary>Records GetCfrSyncAuditAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncAuditAsync(CfrSyncKind kind, CfrSyncAuditQueryDTO query)
        {
            return Record(nameof(GetCfrSyncAuditAsync), query, kind);
        }

        /// <summary>Records GetCfrSyncHistoryAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query)
        {
            return Record(nameof(GetCfrSyncHistoryAsync), query, kind);
        }

        /// <summary>Records RunCfrSyncAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The body.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RunCfrSyncAsync(CfrSyncKind kind, CfrSyncRunDTO input, CancellationToken cancellationToken = default)
        {
            LastToken = cancellationToken;
            return Record(nameof(RunCfrSyncAsync), input, kind);
        }

        /// <summary>Records RetryCfrSyncRowAsync.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The body.</param>
        /// <param name="cancellationToken">The token of the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RetryCfrSyncRowAsync(CfrSyncKind kind, CfrSyncRetryDTO input, CancellationToken cancellationToken = default)
        {
            LastToken = cancellationToken;
            return Record(nameof(RetryCfrSyncRowAsync), input, kind);
        }
    }
}
