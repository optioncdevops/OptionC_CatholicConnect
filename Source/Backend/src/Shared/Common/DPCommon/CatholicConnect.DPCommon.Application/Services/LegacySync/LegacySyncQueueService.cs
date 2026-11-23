namespace CatholicConnect.DPCommon.Application.Services.LegacySync
{
    /// <summary>
    /// Business-logic implementation of ILegacySyncQueueService for the DPCommon library (owner decision O18).
    /// Service Responsibility:
    /// - Adds rows to dbo.LegacySyncQueue for the background worker; needs no legacy key. It never throws and never changes the outcome of the user's save.
    /// </summary>
    public class LegacySyncQueueService(ILegacySyncRepository repository, ILogger<LegacySyncQueueService> logger): ILegacySyncQueueService
    {
        #region POST Methods

        /// <summary>
        /// Asks for one copy to the legacy system.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decision O18: the save answers at once; the background worker of the Diocese API makes the legacy call and retries a failure.
        /// Request Flow: ParishService / ParishProfileService / DioceseService -> LegacySyncQueueService.EnqueueAsync() -> ILegacySyncRepository.EnqueueAsync().
        /// Business Logic: A waiting request for the same kind and row becomes due again (so a change made while the worker runs is copied too).
        /// Repository Interaction: EnqueueAsync.
        /// Response Details: True when stored; false on an exception (logged with the kind and id only).
        /// </remarks>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>True when the request was stored.</returns>
        public async Task<bool> EnqueueAsync(LegacySyncKind kind, int entityId)
        {
            try
            {
                return await repository.EnqueueAsync(kind, entityId) > 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacyQueueAddFailed, kind, entityId);
                return false;
            }
        }

        /// <summary>
        /// Asks for a copy of every live main parish of the diocese that has no legacy link yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The parishes of an Excel import are saved together; one set-based statement queues them all.
        /// Request Flow: ParishImportService.CommitAsync() -> LegacySyncQueueService.EnqueuePendingParishesAsync() -> ILegacySyncRepository.EnqueuePendingParishesAsync().
        /// Business Logic: Parishes already linked or already waiting are left out; mission parishes are never queued.
        /// Repository Interaction: EnqueuePendingParishesAsync.
        /// Response Details: The number of parishes queued; 0 on an exception (logged).
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of parishes queued.</returns>
        public async Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            try
            {
                return await repository.EnqueuePendingParishesAsync(dioceseId);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacyQueueAddFailed, nameof(EnqueuePendingParishesAsync), dioceseId);
                return 0;
            }
        }

        #endregion POST Methods
    }
}
