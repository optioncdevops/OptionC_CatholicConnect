namespace CatholicConnect.ParishAcutis.Application.Services.CfrSync
{
    /// <summary>
    /// Business-logic implementation of ICfrSyncService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the CFR Sync page, reads the overview, the list and the audit through ICfrSyncRepository, reads one bounded batch of source rows and hands it to
    ///   ICfrPushService, answers 412 when CFR is not configured and logs failures. No secret and no password is ever returned or logged; the signed-in user is the one of UserContextData.
    /// </summary>
    public class CfrSyncService(ICfrSyncRepository repository, ICfrPushService pushService, ICfrDataSyncClient cfrClient, UserContextData userContext, ILogger<CfrSyncService> logger): ICfrSyncService
    {
        #region GET Methods

        /// <summary>
        /// Returns the overview of the CFR sync: whether CFR is configured, the batch size, the time of the last push and the counts per entity type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncStatus() -> CfrSyncService.GetCfrSyncStatusAsync -> ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The settings are reported as a flag only; no secret is returned.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync.
        /// Response Details: Success with "Data Retrieved Successfully." and a CfrSyncStatusResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page (the Diocese or the Parish page).</param>
        /// <returns>ResultArgs containing the overview.</returns>
        public async Task<ResultArgs> GetCfrSyncStatusAsync(CfrSyncKind kind)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var counts = await repository.GetCfrSyncStatusAsync(kind);
                    result.ResultData = new CfrSyncStatusResult
                    {
                        Kind = kind,
                        IsConfigured = cfrClient.IsConfigured(kind),
                        BatchSize = CfrSyncLimits.RowsPerBatch,
                        LastRunDate = counts.Max(count => count.LastProcessedDate),
                        Entities = counts
                    };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCfrSyncStatusFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the entities with the status of their latest push.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncList() -> CfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync().
        /// Validation Details: CfrSyncQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search, sort and filters happen in SQL.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncListResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (query.EntityType is not null && !CfrSyncKinds.Includes(kind, query.EntityType.Value))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncEntityTypeInvalid;
                }
                else
                {
                    result.ResultData = await repository.GetCfrSyncListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCfrSyncListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the audit history of one entity, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history of a row on the CFR Sync page.
        /// Request Flow: CfrSyncController.GetCfrSyncAudit() -> CfrSyncService.GetCfrSyncAuditAsync() -> ICfrSyncRepository.GetCfrSyncAuditAsync().
        /// Validation Details: CfrSyncAuditQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A bounded list; no password is ever part of an audit row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncAuditAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a list of CfrSyncAuditResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: the entity type must belong to it.</param>
        /// <param name="query">The entity type and id.</param>
        /// <returns>ResultArgs containing the audit rows.</returns>
        public async Task<ResultArgs> GetCfrSyncAuditAsync(CfrSyncKind kind, CfrSyncAuditQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!CfrSyncKinds.Includes(kind, query.EntityType))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncEntityTypeInvalid;
                }
                else
                {
                    result.ResultData = await repository.GetCfrSyncAuditAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCfrSyncAuditFailed, query.EntityType, query.EntityId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the history of every real push of the kind, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history page of the CFR Sync page (organizations and users, status, outcome, reason and time).
        /// Request Flow: CfrSyncController.GetCfrSyncHistory() -> CfrSyncService.GetCfrSyncHistoryAsync() -> ICfrSyncRepository.GetCfrSyncHistoryAsync().
        /// Validation Details: CfrSyncHistoryQueryDTOValidator ran before the action; the request must carry a user; the entity type must belong to the kind.
        /// Business Logic: Paging, search, sort and filters happen in SQL; no password is ever part of an audit row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncAuditResult; BadRequest for an entity type of the other page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (query.EntityType is not null && !CfrSyncKinds.Includes(kind, query.EntityType.Value))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncEntityTypeInvalid;
                }
                else
                {
                    result.ResultData = await repository.GetCfrSyncHistoryAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCfrSyncHistoryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Pushes one bounded batch of dioceses, parishes and administrators to CFR, or previews it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Sync now" button: the page calls again with the cursor and the run id of the answer until nothing remains.
        /// Request Flow: CfrSyncController.RunCfrSync() -> CfrSyncService.RunCfrSyncAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Validation Details: CfrSyncRunDTOValidator ran before the action; the request must carry a user; CFR must be configured unless the run is a dry run (412).
        /// Business Logic: Reads at most CfrSyncLimits.RowsPerBatch rows after the cursor in the fixed order, pushes them and counts the results. A dry run builds and checks every payload, calls CFR not at all and writes no audit.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: Success with "CFR Sync Batch Completed." (or the preview text) and a CfrSyncRunResult, also when rows failed; UnAuthorized; PreconditionFailed; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: its entities are pushed with its CFR identity.</param>
        /// <param name="input">The scope, the options and the cursor.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        public async Task<ResultArgs> RunCfrSyncAsync(CfrSyncKind kind, CfrSyncRunDTO input, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!input.DryRun && !cfrClient.IsConfigured(kind))
                {
                    AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.CfrSyncNotConfigured, userContext.UserId);
                    result.StatusCode = ErrorCodes.PreconditionFailed;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncNotConfigured;
                }
                else
                {
                    string[] cursor = (input.Cursor ?? string.Empty).Split(CfrSyncConstants.CursorSeparator);
                    var rows = await repository.GetCfrSyncSourceAsync(new CfrSyncSourceQueryDTO
                    {
                        Kind = kind,
                        Scope = input.Scope,
                        EntityId = input.EntityId,
                        IncludeUsers = input.IncludeUsers,
                        UsersOnly = input.UsersOnly,
                        PendingOnly = input.PendingOnly,
                        BatchSize = CfrSyncLimits.RowsPerBatch,
                        AfterStage = cursor.Length == 3 ? ConversionHelper.ToInt32(cursor[0]) : null,
                        AfterOrgId = cursor.Length == 3 ? ConversionHelper.ToInt32(cursor[1]) : null,
                        AfterEntityId = cursor.Length == 3 ? ConversionHelper.ToInt32(cursor[2]) : null
                    });
                    var runId = input.RunId ?? Guid.NewGuid();
                    var rowResults = await pushService.PushBatchAsync(new CfrPushBatchDTO { Rows = rows, RunId = runId, DryRun = input.DryRun }, cancellationToken);
                    int remaining = rows.Count == 0 ? 0 : rows[0].Remaining;
                    result.ResultData = new CfrSyncRunResult
                    {
                        RunId = runId,
                        DryRun = input.DryRun,
                        Processed = rowResults.Count,
                        Succeeded = rowResults.Count(row => row.Status is CfrSyncConstants.StatusSynced or CfrSyncConstants.StatusWouldSend),
                        Failed = rowResults.Count(row => row.Status == CfrSyncConstants.StatusFailed),
                        Skipped = rowResults.Count(row => row.Status == CfrSyncConstants.StatusSkipped),
                        Remaining = remaining,
                        NextCursor = remaining > 0 ? $"{rows[^1].Stage}{CfrSyncConstants.CursorSeparator}{rows[^1].OrgId}{CfrSyncConstants.CursorSeparator}{rows[^1].EntityId}" : null,
                        Rows = rowResults
                    };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = input.DryRun ? ParishAcutisMessages.CfrSyncPreviewCompleted : ParishAcutisMessages.CfrSyncBatchCompleted;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.RunCfrSyncFailed, input.Scope, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Pushes one entity to CFR again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a failed or skipped row.
        /// Request Flow: CfrSyncController.RetryCfrSyncRow() -> CfrSyncService.RetryCfrSyncRowAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Validation Details: CfrSyncRetryDTOValidator ran before the action; the request must carry a user; CFR must be configured (412).
        /// Business Logic: Pushes the one entity (an administrator: every organisation he administers). The history of the parent is not used, so a retry always tries the row.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: Success with "CFR Sync Retry Completed." and a CfrSyncRunResult; UnAuthorized; NotFound when the entity is not (or no longer) a row; PreconditionFailed; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of page: the entity type must belong to it.</param>
        /// <param name="input">The entity type and id.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        public async Task<ResultArgs> RetryCfrSyncRowAsync(CfrSyncKind kind, CfrSyncRetryDTO input, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!CfrSyncKinds.Includes(kind, input.EntityType))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncEntityTypeInvalid;
                }
                else if (!cfrClient.IsConfigured(kind))
                {
                    AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.CfrSyncNotConfigured, userContext.UserId);
                    result.StatusCode = ErrorCodes.PreconditionFailed;
                    result.StatusMessage = ParishAcutisMessages.CfrSyncNotConfigured;
                }
                else
                {
                    var rows = await repository.GetCfrSyncSourceAsync(new CfrSyncSourceQueryDTO
                    {
                        Kind = kind,
                        Scope = CfrSyncScope.Row,
                        EntityType = input.EntityType,
                        EntityId = input.EntityId,
                        IncludeUsers = true,
                        BatchSize = CfrSyncLimits.RowsPerBatch
                    });
                    if (rows.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var runId = Guid.NewGuid();
                        var rowResults = await pushService.PushBatchAsync(new CfrPushBatchDTO { Rows = rows, RunId = runId, DryRun = false }, cancellationToken);
                        result.ResultData = new CfrSyncRunResult
                        {
                            RunId = runId,
                            DryRun = false,
                            Processed = rowResults.Count,
                            Succeeded = rowResults.Count(row => row.Status == CfrSyncConstants.StatusSynced),
                            Failed = rowResults.Count(row => row.Status == CfrSyncConstants.StatusFailed),
                            Skipped = rowResults.Count(row => row.Status == CfrSyncConstants.StatusSkipped),
                            Remaining = 0,
                            NextCursor = null,
                            Rows = rowResults
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishAcutisMessages.CfrSyncRetryCompleted;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.RetryCfrSyncFailed, input.EntityType, input.EntityId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
