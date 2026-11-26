namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSync
{
    /// <summary>
    /// Service contract of the push of source rows to CFR: the skip rules, the payload, the call, the retry after DIOCESE_NOT_ONBOARDED and the audit row of every push.
    /// Service Responsibility:
    /// - Never throws: a refusal, an exception or a skip becomes a row result; a password is never logged, audited or returned.
    /// </summary>
    public interface ICfrPushService
    {
        #region POST Methods

        /// <summary>
        /// Pushes a batch of source rows, in the order given.
        /// </summary>
        /// <remarks>
        /// Purpose: The batch of one RunCfrSync call or one retry.
        /// Request Flow: ICfrSyncService.RunCfrSyncAsync() -> ICfrPushService.PushBatchAsync() -> ICfrPushService.PushRowAsync().
        /// Validation Details: None; the rows come from ICfrSyncRepository.GetCfrSyncSourceAsync().
        /// Business Logic: A row whose parent (the diocese of a parish or of its administrator, the main parish of a mission, the parish of its administrator) failed or was skipped, in this batch or in the latest push before it, is skipped with "Skipped: ... Not Synced.".
        /// Business Logic (time): the batch has a deadline of CfrSyncLimits.BatchDeadlineSeconds; a row not started when it passes is skipped with "Skipped: Time Limit Reached, Run Again To Continue." and the page calls again with the cursor. A caller that gives up stops the batch.
        /// Service Interaction: Calls ICfrPushService.PushRowAsync() once per row.
        /// Response Details: One CfrSyncRowResult per row, in the same order.
        /// </remarks>
        /// <param name="batch">The rows, the run and the dry-run flag.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The row results.</returns>
        Task<List<CfrSyncRowResult>> PushBatchAsync(CfrPushBatchDTO batch, CancellationToken cancellationToken = default);

        /// <summary>
        /// Pushes one source row (or records it as skipped) and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The unit of the CFR sync: one diocese, parish, mission or administrator.
        /// Request Flow: ICfrPushService.PushBatchAsync() -> ICfrPushService.PushRowAsync() -> ICfrPayloadService, ICfrDataSyncClient and ICfrSyncRepository.AddCfrSyncAuditAsync().
        /// Validation Details: The payload is built and checked by ICfrPayloadService before any call.
        /// Business Logic: A skipped or invalid row is not sent. A dry run reports "Would Send" and calls nothing. A parish refused with DIOCESE_NOT_ONBOARDED is sent again once, after its diocese was pushed.
        /// Service Interaction: Calls ICfrPayloadService, ICfrDataSyncClient, ICfrSyncRepository.GetCfrSyncSourceAsync() (the diocese of a retry) and ICfrSyncRepository.AddCfrSyncAuditAsync().
        /// Response Details: The row result; its message never holds the password.
        /// </remarks>
        /// <param name="input">The row, the run, the dry-run flag and an optional skip reason.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The row result.</returns>
        Task<CfrSyncRowResult> PushRowAsync(CfrPushRowDTO input, CancellationToken cancellationToken = default);

        #endregion POST Methods
    }
}
