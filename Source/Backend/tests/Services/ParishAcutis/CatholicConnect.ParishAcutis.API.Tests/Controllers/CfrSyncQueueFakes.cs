namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICfrSyncQueueService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCfrSyncQueueService: ICfrSyncQueueService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCfrSyncQueueAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncQueueAsync(CfrSyncQueueQueryDTO query)
        {
            return Record(nameof(GetCfrSyncQueueAsync), query);
        }

        /// <summary>Records QueueCfrSyncParishAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> QueueCfrSyncParishAsync(CfrSyncQueueParishDTO input)
        {
            return Record(nameof(QueueCfrSyncParishAsync), input);
        }

        /// <summary>Records QueueCfrSyncPendingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> QueueCfrSyncPendingAsync()
        {
            return Record(nameof(QueueCfrSyncPendingAsync));
        }

        /// <summary>Records RetryCfrSyncQueueItemAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RetryCfrSyncQueueItemAsync(CfrSyncQueueRetryDTO input)
        {
            return Record(nameof(RetryCfrSyncQueueItemAsync), input);
        }

        /// <summary>Records QueueParishAfterSaveAsync (not an action of the controller).</summary>
        /// <param name="parishId">The parish.</param>
        /// <returns>True.</returns>
        public Task<bool> QueueParishAfterSaveAsync(int parishId)
        {
            Calls.Add(nameof(QueueParishAfterSaveAsync));
            LastArgument = parishId;
            return Task.FromResult(true);
        }
    }
}
