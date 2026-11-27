namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the DPCommon ILegacySyncQueueService for the ParishProfileService tests: records every request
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
