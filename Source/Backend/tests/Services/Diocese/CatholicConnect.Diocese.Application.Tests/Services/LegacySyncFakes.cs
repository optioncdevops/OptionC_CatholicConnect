namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the DPCommon ILegacySyncService for the LegacyDioceseService (forwarder) tests: records every call and answers what the test sets
    /// (owner decisions O17 and O18).
    /// </summary>
    public sealed class FakeLegacySyncService: ILegacySyncService
    {
        /// <summary>Gets the calls made, as "Method:id".</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets the answer of SyncUserAsync (0 = no login, null = the legacy API could not be asked).</summary>
        public int? UserSiteLoginId { get; set; } = 950;

        /// <summary>Records the call and answers Done.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Done.</returns>
        public Task<LegacySyncOutcome> SyncDioceseAsync(int dioceseId)
        {
            Calls.Add($"{nameof(SyncDioceseAsync)}:{dioceseId}");
            return Task.FromResult(LegacySyncOutcome.Done);
        }

        /// <summary>Records the call and answers Done.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Done.</returns>
        public Task<LegacySyncOutcome> SyncParishAsync(int parishId)
        {
            Calls.Add($"{nameof(SyncParishAsync)}:{parishId}");
            return Task.FromResult(LegacySyncOutcome.Done);
        }

        /// <summary>Records the call and answers UserSiteLoginId.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>UserSiteLoginId.</returns>
        public Task<int?> SyncUserAsync(int userId)
        {
            Calls.Add($"{nameof(SyncUserAsync)}:{userId}");
            return Task.FromResult(UserSiteLoginId);
        }

        /// <summary>Records the call and answers 0.</summary>
        /// <returns>0.</returns>
        public Task<int> DisableRemovedUsersAsync()
        {
            Calls.Add(nameof(DisableRemovedUsersAsync));
            return Task.FromResult(0);
        }

        /// <summary>Records the call and answers Done.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Done.</returns>
        public Task<LegacySyncOutcome> DeleteDioceseAsync(int dioceseId)
        {
            Calls.Add($"{nameof(DeleteDioceseAsync)}:{dioceseId}");
            return Task.FromResult(LegacySyncOutcome.Done);
        }

        /// <summary>Records the call and answers Done.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Done.</returns>
        public Task<LegacySyncOutcome> DeleteParishAsync(int parishId)
        {
            Calls.Add($"{nameof(DeleteParishAsync)}:{parishId}");
            return Task.FromResult(LegacySyncOutcome.Done);
        }
    }

    /// <summary>
    /// Hand-written fake of the DPCommon ILegacySyncQueueService for the ParishService, ParishImportService and DioceseService tests: records every request
    /// (owner decision O18).
    /// </summary>
    public sealed class FakeLegacySyncQueueService: ILegacySyncQueueService
    {
        /// <summary>Gets the calls made, as "EnqueueAsync:Kind:id" or "EnqueuePendingParishesAsync:dioceseId".</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets the answer of every method (false simulates a failure).</summary>
        public bool Result { get; set; } = true;

        /// <summary>Records the request and answers Result.</summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The row identifier.</param>
        /// <returns>Result.</returns>
        public Task<bool> EnqueueAsync(LegacySyncKind kind, int entityId)
        {
            Calls.Add($"{nameof(EnqueueAsync)}:{kind}:{entityId}");
            return Task.FromResult(Result);
        }

        /// <summary>Records the request and answers 1 or 0 from Result.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>1 when Result, else 0.</returns>
        public Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            Calls.Add($"{nameof(EnqueuePendingParishesAsync)}:{dioceseId}");
            return Task.FromResult(Result ? 1 : 0);
        }
    }
}
