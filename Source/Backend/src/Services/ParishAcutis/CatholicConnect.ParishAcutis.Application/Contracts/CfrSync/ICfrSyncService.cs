namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSync
{
    /// <summary>
    /// Service contract of the CFR data sync screen of the ParishAcutis microservice: the overview, the list, the audit history, one bounded batch of the push and the retry of one row.
    /// Service Responsibility:
    /// - Declares the ResultArgs operations used by CfrSyncController; the signed-in user is the one of UserContextData, never a value of a request.
    /// </summary>
    public interface ICfrSyncService
    {
        #region GET Methods

        /// <summary>
        /// Returns the overview of the CFR sync: whether CFR is configured, the batch size, the time of the last push and the counts per entity type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncStatus() -> ICfrSyncService.GetCfrSyncStatusAsync -> ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The settings are reported as a flag only; no secret is returned.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync.
        /// Response Details: Success with "Data Retrieved Successfully." and a CfrSyncStatusResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page (the Diocese or the Parish page).</param>
        /// <returns>ResultArgs containing the overview.</returns>
        Task<ResultArgs> GetCfrSyncStatusAsync(CfrSyncKind kind);

        /// <summary>
        /// Returns one page of the entities with the status of their latest push.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncList() -> ICfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync().
        /// Validation Details: CfrSyncQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search, sort and filters happen in SQL.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncListResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query);

        /// <summary>
        /// Returns the audit history of one entity, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history of a row on the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncAudit() -> ICfrSyncService.GetCfrSyncAuditAsync() -> ICfrSyncRepository.GetCfrSyncAuditAsync().
        /// Validation Details: CfrSyncAuditQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A bounded list; no password is ever part of an audit row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncAuditAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a list of CfrSyncAuditResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: the entity type must belong to it.</param>
        /// <param name="query">The entity type and id.</param>
        /// <returns>ResultArgs containing the audit rows.</returns>
        Task<ResultArgs> GetCfrSyncAuditAsync(CfrSyncKind kind, CfrSyncAuditQueryDTO query);

        /// <summary>
        /// Returns one page of the history of every real push of the kind, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history page of the CFR Sync page (organizations and users, status, outcome, reason and time).
        /// Request Flow: CfrSyncController.GetCfrSyncHistory() -> ICfrSyncService.GetCfrSyncHistoryAsync() -> ICfrSyncRepository.GetCfrSyncHistoryAsync().
        /// Validation Details: CfrSyncHistoryQueryDTOValidator ran before the action; the request must carry a user; the entity type must belong to the kind.
        /// Business Logic: Paging, search, sort and filters happen in SQL; no password is ever part of an audit row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncAuditResult; BadRequest for an entity type of the other page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Pushes one bounded batch of dioceses, parishes and administrators to CFR, or previews it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Sync now" button: the page calls again with the cursor and the run id of the answer until nothing remains.
        /// Request Flow: CfrSyncController.RunCfrSync() -> ICfrSyncService.RunCfrSyncAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Validation Details: CfrSyncRunDTOValidator ran before the action; the request must carry a user; CFR must be configured unless the run is a dry run (412).
        /// Business Logic: Reads at most CfrSyncLimits.RowsPerBatch rows after the cursor in the fixed order, pushes them and counts the results. A dry run builds and checks every payload, calls CFR not at all and writes no audit.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: Success with "CFR Sync Batch Completed." (or the preview text) and a CfrSyncRunResult, also when rows failed; UnAuthorized; PreconditionFailed; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: its entities are pushed with its CFR identity.</param>
        /// <param name="input">The scope, the options and the cursor.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        Task<ResultArgs> RunCfrSyncAsync(CfrSyncKind kind, CfrSyncRunDTO input, CancellationToken cancellationToken = default);

        /// <summary>
        /// Pushes one entity to CFR again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a failed or skipped row.
        /// Request Flow: CfrSyncController.RetryCfrSyncRow() -> ICfrSyncService.RetryCfrSyncRowAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Validation Details: CfrSyncRetryDTOValidator ran before the action; the request must carry a user; CFR must be configured (412).
        /// Business Logic: Pushes the one entity (an administrator: every organisation he administers). The history of the parent is not used, so a retry always tries the row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: Success with "CFR Sync Retry Completed." and a CfrSyncRunResult; UnAuthorized; NotFound when the entity is not (or no longer) a row; PreconditionFailed; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: the entity type must belong to it.</param>
        /// <param name="input">The entity type and id.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        Task<ResultArgs> RetryCfrSyncRowAsync(CfrSyncKind kind, CfrSyncRetryDTO input, CancellationToken cancellationToken = default);

        #endregion POST Methods
    }
}
