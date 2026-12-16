namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICfrSyncQueueRepository: answers with the values a test sets and records every call and every failure written.
    /// </summary>
    public sealed class FakeCfrSyncQueueRepository: ICfrSyncQueueRepository
    {
        /// <summary>Gets or sets the page answered by GetCfrSyncQueueListAsync.</summary>
        public PagedResult<CfrSyncQueueResult> Page { get; set; } = new();

        /// <summary>Gets or sets the rows answered by ClaimCfrSyncQueueAsync.</summary>
        public List<CfrSyncQueueItemResult> Claimed { get; set; } = [];

        /// <summary>Gets or sets the rows affected answered by AddCfrSyncQueueAsync.</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the number answered by AddPendingCfrSyncQueueAsync.</summary>
        public int PendingResult { get; set; } = 4;

        /// <summary>Gets or sets the rows affected answered by RequeueCfrSyncQueueAsync.</summary>
        public int RequeueResult { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether CompleteCfrSyncQueueAsync throws.</summary>
        public bool CompleteThrows { get; set; }

        /// <summary>Gets the parishes passed to AddCfrSyncQueueAsync, in order.</summary>
        public List<int> Added { get; } = [];

        /// <summary>Gets the ids passed to RequeueCfrSyncQueueAsync, in order.</summary>
        public List<long> Requeued { get; } = [];

        /// <summary>Gets the (id, version) pairs passed to CompleteCfrSyncQueueAsync, in order.</summary>
        public List<(long Id, int Version)> Completed { get; } = [];

        /// <summary>Gets the failures passed to FailCfrSyncQueueAsync, in order.</summary>
        public List<CfrSyncQueueFailureDTO> Failures { get; } = [];

        /// <summary>Gets the (maxRows, lockSeconds) pair of every claim, in order.</summary>
        public List<(int MaxRows, int LockSeconds)> Claims { get; } = [];

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CfrSyncQueueResult>> GetCfrSyncQueueListAsync(CfrSyncQueueQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the parish and answers AddResult.</summary>
        /// <param name="parishId">The parish.</param>
        /// <returns>AddResult.</returns>
        public Task<int> AddCfrSyncQueueAsync(int parishId)
        {
            Calls++;
            Added.Add(parishId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Counts the call and answers PendingResult.</summary>
        /// <returns>PendingResult.</returns>
        public Task<int> AddPendingCfrSyncQueueAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PendingResult);
        }

        /// <summary>Records the claim and returns the configured rows.</summary>
        /// <param name="maxRows">The most rows.</param>
        /// <param name="lockSeconds">The seconds of the claim.</param>
        /// <returns>The configured rows.</returns>
        public Task<List<CfrSyncQueueItemResult>> ClaimCfrSyncQueueAsync(int maxRows, int lockSeconds)
        {
            Calls++;
            Claims.Add((maxRows, lockSeconds));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Claimed);
        }

        /// <summary>Records the completion.</summary>
        /// <param name="id">The queue row.</param>
        /// <param name="version">The version.</param>
        /// <returns>One.</returns>
        public Task<int> CompleteCfrSyncQueueAsync(long id, int version)
        {
            Calls++;
            Completed.Add((id, version));
            return CompleteThrows ? throw new InvalidOperationException("test") : Task.FromResult(1);
        }

        /// <summary>Records the failure.</summary>
        /// <param name="input">The failure.</param>
        /// <returns>One.</returns>
        public Task<int> FailCfrSyncQueueAsync(CfrSyncQueueFailureDTO input)
        {
            Calls++;
            Failures.Add(input);
            return Task.FromResult(1);
        }

        /// <summary>Records the id and answers RequeueResult.</summary>
        /// <param name="id">The queue row.</param>
        /// <returns>RequeueResult.</returns>
        public Task<int> RequeueCfrSyncQueueAsync(long id)
        {
            Calls++;
            Requeued.Add(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(RequeueResult);
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrSyncQueueService for the ParishService tests: records every parish queued after a save and answers Result.
    /// </summary>
    public sealed class FakeCfrSyncQueueService: ICfrSyncQueueService
    {
        /// <summary>Gets the parishes passed to QueueParishAfterSaveAsync, in order.</summary>
        public List<int> Queued { get; } = [];

        /// <summary>Gets or sets the answer of QueueParishAfterSaveAsync (false simulates a failure).</summary>
        public bool Result { get; set; } = true;

        /// <summary>Records the parish and answers Result.</summary>
        /// <param name="parishId">The parish.</param>
        /// <returns>Result.</returns>
        public Task<bool> QueueParishAfterSaveAsync(int parishId)
        {
            Queued.Add(parishId);
            return Task.FromResult(Result);
        }

        /// <summary>Not used by the service under test; throws.</summary>
        /// <param name="query">The query.</param>
        /// <returns>Nothing.</returns>
        public Task<ResultArgs> GetCfrSyncQueueAsync(CfrSyncQueueQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the service under test; throws.</summary>
        /// <param name="input">The input.</param>
        /// <returns>Nothing.</returns>
        public Task<ResultArgs> QueueCfrSyncParishAsync(CfrSyncQueueParishDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the service under test; throws.</summary>
        /// <returns>Nothing.</returns>
        public Task<ResultArgs> QueueCfrSyncPendingAsync()
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the service under test; throws.</summary>
        /// <param name="input">The input.</param>
        /// <returns>Nothing.</returns>
        public Task<ResultArgs> RetryCfrSyncQueueItemAsync(CfrSyncQueueRetryDTO input)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrSyncRepository for the queue processor: GetCfrSyncSourceAsync answers one prepared batch per call (an empty batch once they are used up) and records every query.
    /// </summary>
    public sealed class FakeBatchedCfrSyncRepository: ICfrSyncRepository
    {
        /// <summary>Gets the batches answered by GetCfrSyncSourceAsync, one per call, in order.</summary>
        public Queue<List<CfrSyncSourceResult>> Batches { get; } = new();

        /// <summary>Gets the source queries received, in order.</summary>
        public List<CfrSyncSourceQueryDTO> SourceQueries { get; } = [];

        /// <summary>Records the query and returns the next batch.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The next batch, or an empty one.</returns>
        public Task<List<CfrSyncSourceResult>> GetCfrSyncSourceAsync(CfrSyncSourceQueryDTO query)
        {
            SourceQueries.Add(query);
            return Task.FromResult(Batches.Count > 0 ? Batches.Dequeue() : []);
        }

        /// <summary>Not used by the processor; throws.</summary>
        /// <param name="kind">The kind.</param>
        /// <returns>Nothing.</returns>
        public Task<List<CfrSyncEntityCountResult>> GetCfrSyncStatusAsync(CfrSyncKind kind)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the processor; throws.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>Nothing.</returns>
        public Task<PagedResult<CfrSyncListResult>> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the processor; throws.</summary>
        /// <param name="query">The query.</param>
        /// <returns>Nothing.</returns>
        public Task<List<CfrSyncAuditResult>> GetCfrSyncAuditAsync(CfrSyncAuditQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the processor; throws.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>Nothing.</returns>
        public Task<PagedResult<CfrSyncAuditResult>> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the processor; throws.</summary>
        /// <param name="input">The audit row.</param>
        /// <returns>Nothing.</returns>
        public Task<long> AddCfrSyncAuditAsync(CfrAuditDTO input)
        {
            throw new NotSupportedException();
        }
    }
}
