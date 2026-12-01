namespace CatholicConnect.ParishAcutis.Application.Services.CfrSync
{
    /// <summary>
    /// Implementation of ICfrPushService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Applies the skip rules (a failed parent skips its children), builds each payload through ICfrPayloadService, sends it through ICfrDataSyncClient, sends a parish again once after
    ///   its diocese when CFR answers DIOCESE_NOT_ONBOARDED, writes one audit row per real push through ICfrSyncRepository and logs failures. Never throws; the password of a user is
    ///   never logged, audited or returned (it is removed from any text of CFR that echoes it).
    /// </summary>
    public class CfrPushService(ICfrSyncRepository repository, ICfrDataSyncClient client, ICfrPayloadService payloads, ILogger<CfrPushService> logger): ICfrPushService
    {
        #region POST Methods

        /// <summary>
        /// Pushes a batch of source rows, in the order given.
        /// </summary>
        /// <remarks>
        /// Purpose: The batch of one RunCfrSync call or one retry.
        /// Request Flow: CfrSyncService.RunCfrSyncAsync() -> CfrPushService.PushBatchAsync() -> CfrPushService.PushRowAsync().
        /// Validation Details: None; the rows come from ICfrSyncRepository.GetCfrSyncSourceAsync().
        /// Business Logic: A mission whose main parish failed or was skipped is skipped ("Skipped: ... Not Synced."). A user is pushed only when its diocese, parish or mission is enabled: its latest real push succeeded, in this batch or before it; otherwise it is skipped with "Skipped: ... Is Not Enabled. Enable ... First.".
        /// Service Interaction: Calls CfrPushService.PushRowAsync() once per row.
        /// Response Details: One CfrSyncRowResult per row, in the same order.
        /// </remarks>
        /// <param name="batch">The rows, the run and the dry-run flag.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The row results.</returns>
        public async Task<List<CfrSyncRowResult>> PushBatchAsync(CfrPushBatchDTO batch, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(batch);
            var results = new List<CfrSyncRowResult>();
            var accepted = new Dictionary<string, bool>();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(CfrSyncLimits.BatchDeadlineSeconds));
            foreach (var row in batch.Rows)
            {
                string? parentKey = row.Stage switch
                {
                    (int)CfrSyncStage.Mission => $"{nameof(CfrSyncEntityType.Parish)}:{row.MainParishId}",
                    (int)CfrSyncStage.DioceseUser => $"{nameof(CfrSyncEntityType.Diocese)}:{row.OrgId}",
                    (int)CfrSyncStage.ParishUser => $"{(row.MainParishId is null ? nameof(CfrSyncEntityType.Parish) : nameof(CfrSyncEntityType.Mission))}:{row.OrgId}",
                    _ => null
                };
                string? parentMessage = row.Stage switch
                {
                    (int)CfrSyncStage.DioceseUser => ParishAcutisMessages.CfrSyncDioceseNotEnabled,
                    (int)CfrSyncStage.Mission => ParishAcutisMessages.CfrSyncMainParishNotSynced,
                    (int)CfrSyncStage.ParishUser => ParishAcutisMessages.CfrSyncParishNotEnabled,
                    _ => null
                };
                cancellationToken.ThrowIfCancellationRequested();
                bool timeLimitReached = deadline.IsCancellationRequested;
                bool isUser = row.Stage >= (int)CfrSyncStage.DioceseUser;
                bool parentFailed = parentKey is not null && (accepted.TryGetValue(parentKey, out bool parentAccepted) ? !parentAccepted : isUser ? row.ParentState != 1 : row.ParentState == 0);
                string? skipMessage = timeLimitReached ? ParishAcutisMessages.CfrSyncTimeLimitReached : parentFailed ? parentMessage : null;
                var result = await PushRowAsync(new CfrPushRowDTO { Row = row, RunId = batch.RunId, DryRun = batch.DryRun, SkipMessage = skipMessage }, deadline.Token);
                results.Add(result);
                if (row.Stage < (int)CfrSyncStage.DioceseUser)
                {
                    accepted[$"{row.EntityType}:{row.EntityId}"] = result.Status is CfrSyncConstants.StatusSynced or CfrSyncConstants.StatusWouldSend;
                }
            }

            return results;
        }

        /// <summary>
        /// Pushes one source row (or records it as skipped) and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The unit of the CFR sync: one diocese, parish, mission or administrator.
        /// Request Flow: CfrPushService.PushBatchAsync() -> CfrPushService.PushRowAsync() -> ICfrPayloadService, ICfrDataSyncClient and ICfrSyncRepository.AddCfrSyncAuditAsync().
        /// Validation Details: The payload is built and checked by ICfrPayloadService before any call.
        /// Business Logic: A skipped or invalid row is not sent. A dry run reports "Would Send" and calls nothing and writes no audit. A parish refused with DIOCESE_NOT_ONBOARDED is sent again once, after its diocese was pushed.
        /// Service Interaction: Calls ICfrPayloadService, ICfrDataSyncClient, ICfrSyncRepository.GetCfrSyncSourceAsync() (the diocese of a retry) and ICfrSyncRepository.AddCfrSyncAuditAsync().
        /// Response Details: The row result; its message never holds the password.
        /// </remarks>
        /// <param name="input">The row, the run, the dry-run flag and an optional skip reason.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The row result.</returns>
        public async Task<CfrSyncRowResult> PushRowAsync(CfrPushRowDTO input, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            var row = input.Row;
            var result = new CfrSyncRowResult { EntityType = row.EntityType, EntityId = row.EntityId, ParentDioceseId = row.DioceseId, Identifier = row.Identifier, DisplayName = row.DisplayName };
            var status = CfrPayloadStatus.Ready;
            string? note = null;
            CfrDataSyncHttpResult? http = null;
            bool threw = false;
            try
            {
                if (input.SkipMessage is not null)
                {
                    status = CfrPayloadStatus.Skipped;
                    note = input.SkipMessage;
                }
                else if (row.Stage == (int)CfrSyncStage.Diocese)
                {
                    var built = payloads.BuildDiocese(row);
                    status = built.Status;
                    note = built.Message;
                    if (status == CfrPayloadStatus.Ready && !input.DryRun)
                    {
                        http = await client.UpsertDioceseAsync(built.Payload!, cancellationToken);
                    }
                }
                else if (row.Stage is (int)CfrSyncStage.Parish or (int)CfrSyncStage.Mission)
                {
                    var built = payloads.BuildParish(row);
                    status = built.Status;
                    note = built.Message;
                    if (status == CfrPayloadStatus.Ready && !input.DryRun)
                    {
                        http = await client.UpsertParishAsync(built.Payload!, cancellationToken);
                        if (!http.Success && http.ErrorCode == CfrSyncConstants.DioceseNotOnboarded)
                        {
                            if (!client.IsConfigured(CfrSyncKind.Diocese))
                            {
                                status = CfrPayloadStatus.Skipped;
                                note = ParishAcutisMessages.CfrSyncDioceseNotSynced;
                                http = null;
                            }
                            else
                            {
                                var dioceseRows = await repository.GetCfrSyncSourceAsync(new CfrSyncSourceQueryDTO { Kind = CfrSyncKind.Diocese, Scope = CfrSyncScope.Row, EntityType = CfrSyncEntityType.Diocese, EntityId = row.DioceseId, IncludeUsers = false, BatchSize = 1 });
                                var dioceseResult = dioceseRows.Count > 0 ? await PushRowAsync(new CfrPushRowDTO { Row = dioceseRows[0], RunId = input.RunId }, cancellationToken) : null;
                                if (dioceseResult?.Status == CfrSyncConstants.StatusSynced)
                                {
                                    http = await client.UpsertParishAsync(built.Payload!, cancellationToken);
                                }
                                else
                                {
                                    note = ParishAcutisMessages.CfrSyncDioceseFirstFailed;
                                }
                            }
                        }
                    }
                }
                else
                {
                    var built = payloads.BuildUser(row);
                    status = built.Status;
                    note = built.Message;
                    if (status == CfrPayloadStatus.Ready && !input.DryRun)
                    {
                        http = await client.UpsertUserAsync(CfrSyncKinds.OfStage(row.Stage), built.Payload!, cancellationToken);
                    }
                }
            }
            catch (Exception ex)
            {
                threw = true;
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrPushFailed, row.EntityType, row.EntityId);
            }

            if (threw)
            {
                result.Status = CfrSyncConstants.StatusFailed;
                result.ErrorCode = CfrSyncConstants.RequestFailed;
                result.Message = ParishAcutisMessages.CfrSyncRequestFailed;
            }
            else if (status == CfrPayloadStatus.Skipped)
            {
                result.Status = CfrSyncConstants.StatusSkipped;
                result.Outcome = CfrSyncConstants.OutcomeSkipped;
                result.Message = note;
            }
            else if (status == CfrPayloadStatus.Invalid)
            {
                result.Status = CfrSyncConstants.StatusFailed;
                result.ErrorCode = CfrSyncConstants.ValidationFailed;
                result.Message = note;
            }
            else if (http is null)
            {
                result.Status = CfrSyncConstants.StatusWouldSend;
                result.Message = note;
            }
            else if (http.Success)
            {
                result.Status = CfrSyncConstants.StatusSynced;
                result.Outcome = http.Outcome;
                result.HttpStatus = http.StatusCode;
                result.Message = note;
            }
            else
            {
                // A refused request that carried a password never puts the answer of CFR into the API response or the audit text: the answer may echo the request in a form no pattern matches (JSON-escaped, cut in the middle by the length limit).
                // The status code and the error code still tell what happened. Any other answer is shown cut to ErrorBodyMaxLength, after the check.
                bool carriedPassword = !string.IsNullOrEmpty(row.Password);
                string body = carriedPassword ? string.Empty : ConversionHelper.LimitText(http.ErrorBody, CfrSyncLimits.ErrorBodyMaxLength) ?? string.Empty;

                result.Status = CfrSyncConstants.StatusFailed;
                result.ErrorCode = http.ErrorCode ?? CfrSyncConstants.HttpFailed;
                result.HttpStatus = http.StatusCode;
                result.Message = string.Join(' ', new[] { ParishAcutisMessages.CfrSyncHttpFailed.Replace("{0}", http.StatusCode.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal).Replace("{1}", body, StringComparison.Ordinal).Trim(), note }.Where(part => !string.IsNullOrEmpty(part)));
            }

            if (!input.DryRun)
            {
                try
                {
                    await repository.AddCfrSyncAuditAsync(new CfrAuditDTO
                    {
                        RunId = input.RunId,
                        EntityType = row.Stage switch
                        {
                            (int)CfrSyncStage.Diocese => CfrSyncEntityType.Diocese,
                            (int)CfrSyncStage.Parish => CfrSyncEntityType.Parish,
                            (int)CfrSyncStage.Mission => CfrSyncEntityType.Mission,
                            (int)CfrSyncStage.DioceseUser => CfrSyncEntityType.DioceseUser,
                            _ => CfrSyncEntityType.ParishUser
                        },
                        EntityId = row.EntityId,
                        ParentDioceseId = row.DioceseId,
                        Identifier = row.Identifier,
                        DisplayName = ConversionHelper.LimitText(row.DisplayName, CfrSyncLimits.DisplayNameMaxLength),
                        Success = result.Status == CfrSyncConstants.StatusSynced,
                        Outcome = ConversionHelper.LimitText(result.Outcome, CfrSyncLimits.OutcomeMaxLength),
                        ErrorCode = ConversionHelper.LimitText(result.ErrorCode, CfrSyncLimits.ErrorCodeMaxLength),
                        ErrorMessage = ConversionHelper.LimitText(result.Status == CfrSyncConstants.StatusSynced ? null : result.Message, CfrSyncLimits.ErrorMessageMaxLength),
                        DryRun = false
                    });
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, ParishAcutisLogMessages.CfrAuditWriteFailed, row.EntityType, row.EntityId);
                }
            }

            return result;
        }

        #endregion POST Methods
    }
}
