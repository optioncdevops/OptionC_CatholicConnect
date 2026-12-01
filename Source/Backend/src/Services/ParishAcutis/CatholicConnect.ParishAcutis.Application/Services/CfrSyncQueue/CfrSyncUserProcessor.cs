namespace CatholicConnect.ParishAcutis.Application.Services.CfrSyncQueue
{
    /// <summary>
    /// Implementation of ICfrSyncUserProcessor: pushes the users added or changed in the Diocese and Parish portals to CFR when their organization is enabled (script 606).
    /// Service Responsibility:
    /// - Reads the users to push through ICfrSyncUserRepository, builds their rows through ICfrSyncRepository, pushes them through ICfrPushService and records the result.
    /// </summary>
    public class CfrSyncUserProcessor(ICfrSyncUserRepository users, ICfrSyncRepository source, ICfrPushService pushService, ICfrDataSyncClient cfrClient, ILogger<CfrSyncUserProcessor> logger): ICfrSyncUserProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Pushes the users that are new, changed or due for a retry, for the Diocese and the Parish page.
        /// </summary>
        /// <remarks>
        /// Purpose: One round of the CFR user worker.
        /// Request Flow: CfrSyncUserWorker -> CfrSyncUserProcessor.ProcessPendingAsync() -> ICfrSyncUserRepository, ICfrSyncRepository and ICfrPushService.
        /// Validation Details: A kind whose CFR identity is not configured is skipped.
        /// Business Logic: Every listed user is pushed through the same rows, order and skip rules as the manual sync. CFR (CreateUser with the same external user id and a new e-mail) retires the old entry of this
        /// product and organization and creates a new one for the new e-mail, so an e-mail change needs only this push; the old CFR identity keeps its other products. The result is recorded with the current e-mail,
        /// a failure waits before the next try. No exception leaves the round.
        /// Repository Interaction: Calls ICfrSyncUserRepository, ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: The number of users handled in this round.
        /// </remarks>
        /// <param name="cancellationToken">Cancelled when the host stops.</param>
        /// <returns>The number of users handled.</returns>
        public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
        {
            int handled = 0;
            try
            {
                foreach (var kind in new[] { CfrSyncKind.Diocese, CfrSyncKind.Parish })
                {
                    if (!cfrClient.IsConfigured(kind))
                    {
                        continue;
                    }

                    var pending = await users.GetPendingCfrSyncUsersAsync(new CfrSyncUserQueryDTO { Kind = kind, BatchSize = CfrSyncUserLimits.RowsPerRound, MaxAttempts = CfrSyncUserLimits.MaxAttempts });
                    foreach (var item in pending)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            if (!Enum.TryParse<CfrSyncEntityType>(item.EntityType, out var entityType))
                            {
                                continue;
                            }

                            var rows = await source.GetCfrSyncSourceAsync(new CfrSyncSourceQueryDTO
                            {
                                Kind = kind,
                                Scope = CfrSyncScope.Row,
                                EntityType = entityType,
                                EntityId = item.EntityId,
                                IncludeUsers = true,
                                BatchSize = CfrSyncLimits.RowsPerBatch
                            });
                            if (rows.Count == 0)
                            {
                                continue;
                            }

                            var rowResults = await pushService.PushBatchAsync(new CfrPushBatchDTO { Rows = rows, RunId = Guid.NewGuid(), DryRun = false }, cancellationToken);
                            _ = await users.SaveCfrSyncUserResultAsync(new CfrSyncUserResultDTO
                            {
                                EntityType = entityType,
                                EntityId = item.EntityId,
                                Success = rowResults.All(row => row.Status == CfrSyncConstants.StatusSynced),
                                Attempts = item.Attempts,
                                DelayMinutes = item.Attempts switch
                                {
                                    (int)DefaultNumber.Zero => CfrSyncQueueLimits.FirstRetryMinutes,
                                    (int)DefaultNumber.One => CfrSyncQueueLimits.SecondRetryMinutes,
                                    (int)DefaultNumber.Two => CfrSyncQueueLimits.ThirdRetryMinutes,
                                    _ => CfrSyncQueueLimits.LaterRetryMinutes
                                }
                            });
                            handled++;
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            // One user that cannot be pushed or recorded must not stop the rest of the round; it is listed again in a later round.
                            AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrUserItemFailed, item.EntityId, item.EntityType);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return handled;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrUserRoundFailed);
            }

            return handled;
        }

        #endregion PUT Methods
    }
}
