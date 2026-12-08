namespace CatholicConnect.JobPortal.Application.Services.BackgroundJob
{
    /// <summary>
    /// One round of the Job Portal background worker (phase JP6, PHASE.md A2, A5, A6, D6-8 to D6-16).
    /// Service Responsibility:
    /// - Takes the lease of the round (none: logs at Information and does nothing); runs alert batches until none is due, the batch limit of the round is reached
    ///   or the lease is lost; mails one digest per account of the unread notices of the last hours only when NoticeMail:Enabled and SMTPMailConfig:SendMailFlag
    ///   are both on (minors never: the procedure does not return them); deletes old read notices in batches; releases the lease.
    /// - Is the only try / catch of the round and never throws, so the host never stops. Logs counts and ids only: no e-mail, name, alert name or search text.
    /// </summary>
    public class BackgroundJobService(IBackgroundJobRepository repository, ISmtpMailService mailService, IOptions<BackgroundJobSetting> jobOptions, IOptions<NoticeMailSetting> mailOptions, IOptions<SmtpMailConfig> smtpOptions, ILogger<BackgroundJobService> logger): IBackgroundJobService
    {
        #region PUT Methods

        /// <summary>
        /// Runs one round for the holder.
        /// </summary>
        /// <remarks>
        /// Purpose: The work of one tick of JobPortalWorker (D6-12).
        /// Request Flow: JobPortalWorker.ExecuteAsync() -> BackgroundJobService.RunRoundAsync() -> IBackgroundJobRepository (usp_AlertRun_Manage 1 to 5),
        /// ISmtpMailService.
        /// Business Logic: (1) the lease (BackgroundJob:LeaseMinutes); held by another instance: Information log, LeaseTaken false, nothing done. (2) alert batches
        /// of BackgroundJob:AlertBatchSize, at most MaxAlertBatchesPerRound, until a batch claims fewer than its size; each batch renews the lease and a lost lease
        /// stops the round (Warning); a failed account of a batch is logged at Error with its id and the SQL error number. (3) the mail step only when both mail
        /// switches are on: one claim of NoticeMail:BatchSize accounts (the notices are stamped mailed before sending, at most once), one digest per adult account
        /// with the sentences of NoticeService.NoticeText (HTML-encoded) and the NoticeMail:AppUrl link; a failed send is logged with the account id and not
        /// retried; without an AppUrl that is an absolute http or https address (empty, a placeholder such as "&lt;set-at-deployment&gt;", a relative path or another
        /// scheme such as javascript:) the step logs a Warning and sends nothing. (4) clean-up batches of BackgroundJob:CleanupBatchSize, at most
        /// MaxCleanupBatchesPerRound, until a batch deletes fewer than its size. (5) the lease is released. Two Information lines carry the counts and the duration.
        /// Response Details: A BackgroundRoundResult; Failed true after an exception (logged at Error); the lease of a failed round expires by itself.
        /// </remarks>
        /// <param name="holder">The instance that takes the lease.</param>
        /// <param name="cancellationToken">Signalled when the host stops (no new batch starts after it).</param>
        /// <returns>What the round did.</returns>
        public async Task<BackgroundRoundResult> RunRoundAsync(string holder, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var round = new BackgroundRoundResult();
            var setting = jobOptions.Value;
            var mail = mailOptions.Value;
            try
            {
                var lease = new JobLeaseDTO { Name = JobAlertLimits.LeaseName, Holder = holder, LeaseMinutes = setting.LeaseMinutes };
                var taken = await repository.TakeLeaseAsync(lease);
                if (taken.Result != (int)AlertStatus.Done)
                {
                    AppLogger.LogInformation(logger, null, JobPortalLogMessages.BackgroundRoundSkipped);
                    round.DurationMs = watch.ElapsedMilliseconds;
                    return round;
                }

                round.LeaseTaken = true;
                var alertBatch = new JobBatchDTO { Name = lease.Name, Holder = holder, LeaseMinutes = setting.LeaseMinutes, BatchSize = setting.AlertBatchSize };
                while (round.AlertBatches < setting.MaxAlertBatchesPerRound && !cancellationToken.IsCancellationRequested)
                {
                    var batch = await repository.RunAlertBatchAsync(alertBatch);
                    if (batch.Result != (int)AlertStatus.Done)
                    {
                        round.LeaseLost = true;
                        break;
                    }

                    round.AlertBatches++;
                    round.AlertsRun += batch.AlertsRun;
                    round.AlertsFailed += batch.AlertsFailed;
                    round.JobsSent += batch.JobsSent;
                    round.NoticesWritten += batch.NoticesWritten;
                    round.NoticesRaised += batch.NoticesRaised;
                    if (batch.FailedAccountId is not null)
                    {
                        AppLogger.LogError(logger, null, JobPortalLogMessages.BackgroundAlertAccountFailed, batch.FailedAccountId.Value, batch.FailedErrorNumber ?? (int)DefaultNumber.Zero);
                    }

                    if (batch.AlertsClaimed < alertBatch.BatchSize)
                    {
                        break;
                    }
                }

                round.MailStepRan = !round.LeaseLost && mail.Enabled && smtpOptions.Value.IsSendEnabled && !cancellationToken.IsCancellationRequested;
                bool appUrlUsable = Uri.TryCreate(mail.AppUrl, UriKind.Absolute, out var appUri) && (appUri.Scheme == Uri.UriSchemeHttps || appUri.Scheme == Uri.UriSchemeHttp);
                if (round.MailStepRan && !appUrlUsable)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.NoticeMailNoAppUrl);
                    round.MailStepRan = false;
                }

                if (round.MailStepRan)
                {
                    var claimed = await repository.ClaimMailBatchAsync(new MailBatchDTO { Name = lease.Name, Holder = holder, LeaseMinutes = setting.LeaseMinutes, BatchSize = mail.BatchSize, MaxAgeHours = mail.MaxAgeHours });
                    round.LeaseLost = claimed.Result != (int)AlertStatus.Done;
                    foreach (var recipient in claimed.Recipients)
                    {
                        List<MailNoticeResult> notices = [.. claimed.Notices.Where(notice => notice.AccountId == recipient.AccountId)];
                        if (notices.Count == 0)
                        {
                            continue;
                        }

                        string subject = notices.Count == 1 ? JobPortalMailContents.NoticeDigestSubjectOne : string.Format(CultureInfo.InvariantCulture, JobPortalMailContents.NoticeDigestSubject, notices.Count);
                        string items = string.Concat(notices.Select(notice => string.Format(CultureInfo.InvariantCulture, JobPortalMailContents.NoticeDigestItem, WebUtility.HtmlEncode(NoticeService.NoticeText(notice)))));
                        string body = string.Format(CultureInfo.InvariantCulture, JobPortalMailContents.NoticeDigestBody, WebUtility.HtmlEncode(recipient.FirstName), WebUtility.HtmlEncode(subject), items, WebUtility.HtmlEncode(mail.AppUrl));
                        bool sent;
                        try
                        {
                            sent = await mailService.SendMailAsync(subject, body, recipient.Email, cancellationToken: cancellationToken);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            sent = false;        // logged below without the exception: an SMTP error text can name the address
                        }

                        if (!sent)
                        {
                            AppLogger.LogWarning(logger, null, JobPortalLogMessages.NoticeMailFailed, recipient.AccountId);
                        }

                        if (sent)
                        {
                            round.MailsSent++;
                        }
                        else
                        {
                            round.MailsFailed++;
                        }
                    }
                }

                var cleanup = new CleanupBatchDTO { Name = lease.Name, Holder = holder, LeaseMinutes = setting.LeaseMinutes, BatchSize = setting.CleanupBatchSize, RetentionDays = setting.NoticeRetentionDays };
                int cleanupBatches = (int)DefaultNumber.Zero;
                while (!round.LeaseLost && cleanupBatches < setting.MaxCleanupBatchesPerRound && !cancellationToken.IsCancellationRequested)
                {
                    var cleaned = await repository.CleanupAsync(cleanup);
                    if (cleaned.Result != (int)AlertStatus.Done)
                    {
                        round.LeaseLost = true;
                        break;
                    }

                    cleanupBatches++;
                    round.NoticesDeleted += cleaned.NoticesDeleted;
                    round.SentDeleted += cleaned.SentDeleted;
                    if (cleaned.NoticesDeleted < cleanup.BatchSize && cleaned.SentDeleted < cleanup.BatchSize)
                    {
                        break;
                    }
                }

                if (round.LeaseLost)
                {
                    AppLogger.LogWarning(logger, null, JobPortalLogMessages.BackgroundLeaseLost, round.AlertBatches);
                }
                else
                {
                    _ = await repository.ReleaseLeaseAsync(lease);
                }

                round.DurationMs = watch.ElapsedMilliseconds;
                AppLogger.LogInformation(logger, null, JobPortalLogMessages.BackgroundRoundAlerts, round.AlertBatches, round.AlertsRun, round.AlertsFailed, round.JobsSent, round.NoticesWritten, round.NoticesRaised);
                AppLogger.LogInformation(logger, null, JobPortalLogMessages.BackgroundRoundDone, round.MailsSent, round.MailsFailed, round.NoticesDeleted, round.SentDeleted, round.DurationMs);
            }
            catch (Exception ex)
            {
                round.Failed = true;
                round.DurationMs = watch.ElapsedMilliseconds;
                AppLogger.LogError(logger, ex, JobPortalLogMessages.BackgroundRoundFailed, round.DurationMs);
            }

            return round;
        }

        #endregion PUT Methods
    }
}
