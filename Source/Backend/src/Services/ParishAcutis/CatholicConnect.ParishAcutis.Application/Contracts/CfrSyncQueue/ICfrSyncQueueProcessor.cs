namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSyncQueue
{
    /// <summary>
    /// Service contract of one round of the CFR sync worker of the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Takes the due rows of ParishAcutis.CfrSyncQueue, pushes each parish (with its missions and the users of both) to CFR in batches, and ends or reschedules the row. It never throws.
    /// </summary>
    public interface ICfrSyncQueueProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Handles the due rows of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: Send the parishes saved in Acutis to CFR in the background and retry the failures.
        /// Request Flow: CfrSyncQueueWorker -> ICfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository, ICfrSyncRepository and ICfrPushService.
        /// Validation Details: None.
        /// Business Logic: Nothing happens when CFR is not configured for the Parish page (the rows wait). A claimed parish is pushed in batches of CfrSyncLimits.RowsPerBatch rows (scope One, users included); a row whose push failed (or whose rows were skipped because a parent failed) is tried again after 1, 5, 30, then 60 minutes and given up after CfrSyncQueueLimits.MaxAttempts attempts; a row with nothing left to push, or whose rows were all accepted or skipped for their own data, is ended.
        /// Service Interaction: Calls ICfrSyncQueueRepository, ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: The number of queue rows handled; 0 on an exception of the claim itself (logged).
        /// </remarks>
        /// <param name="cancellationToken">Cancelled when the host stops; the calls to CFR are then abandoned.</param>
        /// <returns>The number of rows handled.</returns>
        Task<int> ProcessDueAsync(CancellationToken cancellationToken = default);

        #endregion PUT Methods
    }
}
