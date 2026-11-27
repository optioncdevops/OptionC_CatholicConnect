namespace CatholicConnect.DPCommon.Application.Services.LegacySync
{
    /// <summary>
    /// Business-logic implementation of ILegacySyncProcessor for the DPCommon library (owner decision O18).
    /// Service Responsibility:
    /// - One round of the background worker over dbo.LegacySyncQueue and the sweep of the legacy logins of removed accounts; the legacy calls themselves are
    ///   ILegacySyncService. It never throws: the worker keeps running whatever one round meets.
    /// </summary>
    public class LegacySyncProcessor(ILegacySyncRepository repository, ILegacySyncService syncService, ILegacyDioceseSyncClient client, IOptions<LegacyDioceseApiSetting> options, ILogger<LegacySyncProcessor> logger): ILegacySyncProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Handles the due rows of dbo.LegacySyncQueue.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decision O18: copy the saves of every portal to the legacy system in the background and retry the failures.
        /// Request Flow: LegacySyncWorker (Diocese API) -> LegacySyncProcessor.ProcessDueAsync() -> ILegacySyncRepository.ClaimAsync() and ILegacySyncService per row.
        /// Business Logic: Nothing happens when the legacy sync is not configured (the rows wait). Up to LegacyDioceseApi:QueueBatchSize due rows are claimed for
        /// LegacySyncLimits.QueueLockSeconds (dioceses before parishes). Each row runs its kind (Diocese, Parish, DioceseDelete, ParishDelete); Done or Skipped
        /// ends the row (it is kept when the same copy was asked for again meanwhile, so it runs again with the newest values); Failed schedules it again after
        /// 1, 5, 30, then 60 minutes and gives it up (Status 1, logged) once LegacyDioceseApi:QueueMaxAttempts attempts failed.
        /// Repository Interaction: ClaimAsync, CompleteAsync, FailAsync.
        /// Response Details: The number of rows handled; a row that throws is logged and left to its claim expiry while the rest of the batch still runs; 0 on an exception of the claim itself (logged).
        /// </remarks>
        /// <returns>The number of rows handled.</returns>
        public async Task<int> ProcessDueAsync()
        {
            try
            {
                if (!client.IsConfigured)
                {
                    return 0;
                }

                var setting = options.Value;
                var items = await repository.ClaimAsync(setting.QueueBatchSize, LegacySyncLimits.QueueLockSeconds);
                int handled = 0;
                foreach (var item in items)
                {
                    try
                    {
                        var outcome = item.Kind switch
                        {
                            LegacySyncKind.Diocese => await syncService.SyncDioceseAsync(item.EntityId),
                            LegacySyncKind.Parish => await syncService.SyncParishAsync(item.EntityId),
                            LegacySyncKind.DioceseDelete => await syncService.DeleteDioceseAsync(item.EntityId),
                            LegacySyncKind.ParishDelete => await syncService.DeleteParishAsync(item.EntityId),
                            _ => LegacySyncOutcome.Skipped
                        };
                        if (outcome == LegacySyncOutcome.Failed)
                        {
                            bool giveUp = item.Attempts + 1 >= setting.QueueMaxAttempts;
                            _ = await repository.FailAsync(new LegacySyncQueueFailureDTO
                            {
                                Id = item.Id,
                                Version = item.Version,
                                Reason = DPCommonLogMessages.LegacyQueueFailedReason,
                                DelayMinutes = item.Attempts switch
                                {
                                    (int)DefaultNumber.Zero => LegacySyncLimits.FirstRetryMinutes,
                                    (int)DefaultNumber.One => LegacySyncLimits.SecondRetryMinutes,
                                    (int)DefaultNumber.Two => LegacySyncLimits.ThirdRetryMinutes,
                                    _ => LegacySyncLimits.LaterRetryMinutes
                                },
                                GiveUp = giveUp
                            });
                            if (giveUp)
                            {
                                AppLogger.LogError(logger, null, DPCommonLogMessages.LegacyQueueItemGivenUp, item.Kind, item.EntityId, item.Attempts + 1);
                            }
                        }
                        else
                        {
                            _ = await repository.CompleteAsync(item.Id, item.Version);
                        }

                        handled++;
                    }
                    catch (Exception ex)
                    {
                        // One row that cannot be ended or rescheduled must not stop the rest of the batch; its claim expires and the row is retried.
                        AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacyQueueItemFailed, item.Id, item.Kind, item.EntityId);
                    }
                }

                return handled;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacyQueueRoundFailed);
                return 0;
            }
        }

        /// <summary>
        /// Disables the legacy logins of removed accounts.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decision O18: the sweep of the background worker (every LegacyDioceseApi:RemovedUsersSweepMinutes) replaces the catch-up that ran inside
        /// school page calls, and also covers closed and deleted dioceses.
        /// Request Flow: LegacySyncWorker (Diocese API) -> LegacySyncProcessor.SweepRemovedUsersAsync() -> ILegacySyncService.DisableRemovedUsersAsync().
        /// Business Logic: Nothing happens when the legacy sync is not configured.
        /// Service Interaction: Calls ILegacySyncService.DisableRemovedUsersAsync().
        /// Response Details: The number of logins disabled; 0 on an exception (logged).
        /// </remarks>
        /// <returns>The number of logins disabled.</returns>
        public async Task<int> SweepRemovedUsersAsync()
        {
            try
            {
                return client.IsConfigured ? await syncService.DisableRemovedUsersAsync() : 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacyQueueRoundFailed);
                return 0;
            }
        }

        #endregion PUT Methods
    }
}
