namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.BackgroundJob
{
    /// <summary>
    /// The counts of one alert batch (usp_AlertRun_Manage 3, PHASE.md D6-9): ids and numbers only, no personal data.
    /// </summary>
    public class AlertBatchResult
    {
        /// <summary>Gets or sets 1, or AlertStatus.LeaseHeld (-12) when the instance no longer holds the lease (nothing done).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the due alerts the batch claimed.</summary>
        public int AlertsClaimed { get; set; }

        /// <summary>Gets or sets the alerts run (sent or found nothing).</summary>
        public int AlertsRun { get; set; }

        /// <summary>Gets or sets the alerts whose account failed (delayed, or paused by the system at the fifth failure).</summary>
        public int AlertsFailed { get; set; }

        /// <summary>Gets or sets the jobs sent (JobAlertSent rows written).</summary>
        public int JobsSent { get; set; }

        /// <summary>Gets or sets the kind-9 notices written.</summary>
        public int NoticesWritten { get; set; }

        /// <summary>Gets or sets the unread kind-9 notices raised (coalesced).</summary>
        public int NoticesRaised { get; set; }

        /// <summary>Gets or sets the first account that failed, or null.</summary>
        public int? FailedAccountId { get; set; }

        /// <summary>Gets or sets the SQL error number of that failure, or null.</summary>
        public int? FailedErrorNumber { get; set; }
    }

    /// <summary>
    /// The counts of one clean-up batch (usp_AlertRun_Manage 5, D6-15).
    /// </summary>
    public class CleanupBatchResult
    {
        /// <summary>Gets or sets 1, or AlertStatus.LeaseHeld (-12).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the read notices deleted.</summary>
        public int NoticesDeleted { get; set; }

        /// <summary>Gets or sets the old sent rows of jobs no longer open deleted.</summary>
        public int SentDeleted { get; set; }
    }

    /// <summary>
    /// An account the notice digest is mailed to (usp_AlertRun_Manage 4, D6-13): a current adult; the address is read by the procedure, never from a request.
    /// Never logged.
    /// </summary>
    public class MailRecipientResult
    {
        /// <summary>Gets or sets the account id.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name (the greeting).</summary>
        public string FirstName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One notice of a mail batch: the notice with what its sentence needs, and its account.
    /// </summary>
    public class MailNoticeResult: NoticeResult
    {
        /// <summary>Gets or sets the account the notice belongs to.</summary>
        public int AccountId { get; set; }
    }

    /// <summary>
    /// One claimed mail batch (usp_AlertRun_Manage 4): the Result, the recipients and their notices (stamped MailedAt already).
    /// </summary>
    public class MailBatchResult
    {
        /// <summary>Gets or sets 1, or AlertStatus.LeaseHeld (-12).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the accounts to mail.</summary>
        public List<MailRecipientResult> Recipients { get; set; } = [];

        /// <summary>Gets or sets their notices, newest first per account.</summary>
        public List<MailNoticeResult> Notices { get; set; } = [];
    }

    /// <summary>
    /// What one round of the background worker did (BackgroundJobService.RunRoundAsync, D6-12): the counts that are logged; ids and numbers only.
    /// </summary>
    public class BackgroundRoundResult
    {
        /// <summary>Gets or sets a value indicating whether the round took the lease (false: another instance holds it, nothing done).</summary>
        public bool LeaseTaken { get; set; }

        /// <summary>Gets or sets a value indicating whether the lease was lost during the round (the round stopped).</summary>
        public bool LeaseLost { get; set; }

        /// <summary>Gets or sets a value indicating whether the round ended with an exception (logged).</summary>
        public bool Failed { get; set; }

        /// <summary>Gets or sets the alert batches run.</summary>
        public int AlertBatches { get; set; }

        /// <summary>Gets or sets the alerts run.</summary>
        public int AlertsRun { get; set; }

        /// <summary>Gets or sets the alerts that failed.</summary>
        public int AlertsFailed { get; set; }

        /// <summary>Gets or sets the jobs sent.</summary>
        public int JobsSent { get; set; }

        /// <summary>Gets or sets the notices written.</summary>
        public int NoticesWritten { get; set; }

        /// <summary>Gets or sets the notices raised.</summary>
        public int NoticesRaised { get; set; }

        /// <summary>Gets or sets a value indicating whether the mail step ran (NoticeMail:Enabled and SMTPMailConfig:SendMailFlag both on).</summary>
        public bool MailStepRan { get; set; }

        /// <summary>Gets or sets the digests sent.</summary>
        public int MailsSent { get; set; }

        /// <summary>Gets or sets the digests that failed (logged, not retried).</summary>
        public int MailsFailed { get; set; }

        /// <summary>Gets or sets the read notices deleted.</summary>
        public int NoticesDeleted { get; set; }

        /// <summary>Gets or sets the old sent rows deleted.</summary>
        public int SentDeleted { get; set; }

        /// <summary>Gets or sets how long the round took, in milliseconds.</summary>
        public long DurationMs { get; set; }
    }
}
