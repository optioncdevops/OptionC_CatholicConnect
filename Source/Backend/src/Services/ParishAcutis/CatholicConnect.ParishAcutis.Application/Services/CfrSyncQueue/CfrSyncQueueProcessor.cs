namespace CatholicConnect.ParishAcutis.Application.Services.CfrSyncQueue
{
    /// <summary>
    /// Business-logic implementation of ICfrSyncQueueProcessor for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - One round of the CFR sync worker over ParishAcutis.CfrSyncQueue: it reads the rows of a parish (the parish, its missions and the users of both) in batches, hands each batch to
    ///   ICfrPushService (the same rows, order, skip rules and audit as the manual run) and ends or reschedules the queue row. It never throws: the worker keeps running whatever one round meets.
    /// </summary>
    public class CfrSyncQueueProcessor(ICfrSyncQueueRepository queue, ICfrSyncRepository source, ICfrPushService pushService, ICfrDataSyncClient cfrClient, ILogger<CfrSyncQueueProcessor> logger): ICfrSyncQueueProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Handles the due rows of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: Send the parishes saved in Acutis to CFR in the background and retry the failures.
        /// Request Flow: CfrSyncQueueWorker -> CfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository, ICfrSyncRepository and ICfrPushService.
        /// Validation Details: None.
        /// Business Logic: Nothing happens when CFR is not configured for the Parish page (the rows wait). A claimed parish is pushed in batches of CfrSyncLimits.RowsPerBatch rows (scope One, users included, at most CfrSyncQueueLimits.MaxBatchesPerAttempt batches); a row whose push failed, or whose rows were skipped because a parent was not synced, is tried again after 1, 5, 30, then 60 minutes and given up after CfrSyncQueueLimits.MaxAttempts attempts; a row with nothing left to push, or whose rows were all accepted or skipped for their own data (a user without an e-mail), is ended.
        /// Service Interaction: Calls ICfrSyncQueueRepository (claim, complete, fail), ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: The number of queue rows handled; a row that throws is logged and left to its claim expiry while the rest of the round still runs; 0 on an exception of the claim itself (logged).
        /// </remarks>
        /// <param name="cancellationToken">Cancelled when the host stops; the calls to CFR are then abandoned.</param>
        /// <returns>The number of rows handled.</returns>
        public async Task<int> ProcessDueAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                if (!cfrClient.IsConfigured(CfrSyncKind.Parish))
                {
                    return 0;
                }

                var items = await queue.ClaimCfrSyncQueueAsync(CfrSyncQueueLimits.RowsPerRound, CfrSyncQueueLimits.LockSeconds);
                int handled = 0;
                foreach (var item in items)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        var runId = Guid.NewGuid();
                        int notDone = 0;
                        int batches = 0;
                        int? afterStage = null;
                        int? afterOrgId = null;
                        int? afterEntityId = null;
                        int remaining;
                        do
                        {
                            var rows = await source.GetCfrSyncSourceAsync(new CfrSyncSourceQueryDTO
                            {
                                Kind = CfrSyncKind.Parish,
                                Scope = CfrSyncScope.One,
                                EntityId = item.ParishId,
                                IncludeUsers = true,
                                BatchSize = CfrSyncLimits.RowsPerBatch,
                                AfterStage = afterStage,
                                AfterOrgId = afterOrgId,
                                AfterEntityId = afterEntityId
                            });
                            var rowResults = await pushService.PushBatchAsync(new CfrPushBatchDTO { Rows = rows, RunId = runId, DryRun = false }, cancellationToken);
                            notDone += rowResults.Count(row => row.Status == CfrSyncConstants.StatusFailed || (row.Status == CfrSyncConstants.StatusSkipped && (row.Message == ParishAcutisMessages.CfrSyncDioceseNotSynced || row.Message == ParishAcutisMessages.CfrSyncMainParishNotSynced || row.Message == ParishAcutisMessages.CfrSyncParishNotSynced || row.Message == ParishAcutisMessages.CfrSyncTimeLimitReached)));
                            remaining = rows.Count == 0 ? 0 : rows[0].Remaining;
                            afterStage = rows.Count == 0 ? null : rows[^1].Stage;
                            afterOrgId = rows.Count == 0 ? null : rows[^1].OrgId;
                            afterEntityId = rows.Count == 0 ? null : rows[^1].EntityId;
                            batches++;
                        }
                        while (remaining > 0 && batches < CfrSyncQueueLimits.MaxBatchesPerAttempt);

                        if (notDone > 0 || remaining > 0)
                        {
                            bool giveUp = item.Attempts + 1 >= CfrSyncQueueLimits.MaxAttempts;
                            _ = await queue.FailCfrSyncQueueAsync(new CfrSyncQueueFailureDTO
                            {
                                Id = item.Id,
                                Version = item.Version,
                                Reason = ParishAcutisMessages.CfrSyncQueueFailedReason,
                                DelayMinutes = item.Attempts switch
                                {
                                    (int)DefaultNumber.Zero => CfrSyncQueueLimits.FirstRetryMinutes,
                                    (int)DefaultNumber.One => CfrSyncQueueLimits.SecondRetryMinutes,
                                    (int)DefaultNumber.Two => CfrSyncQueueLimits.ThirdRetryMinutes,
                                    _ => CfrSyncQueueLimits.LaterRetryMinutes
                                },
                                GiveUp = giveUp
                            });
                            if (giveUp)
                            {
                                AppLogger.LogError(logger, null, ParishAcutisLogMessages.CfrQueueItemGivenUp, item.ParishId, item.Attempts + 1);
                            }
                        }
                        else
                        {
                            _ = await queue.CompleteCfrSyncQueueAsync(item.Id, item.Version);
                        }

                        handled++;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        // One row that cannot be pushed, ended or rescheduled must not stop the rest of the round; its claim expires and the row is tried again.
                        AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrQueueItemFailed, item.Id, item.ParishId);
                    }
                }

                return handled;
            }
            catch (OperationCanceledException)
            {
                return 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrQueueRoundFailed);
                return 0;
            }
        }

        #endregion PUT Methods
    }
}
