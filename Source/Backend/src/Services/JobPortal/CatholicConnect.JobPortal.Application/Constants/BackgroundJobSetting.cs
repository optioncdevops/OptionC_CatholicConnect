namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// The settings of the Job Portal background worker (section BackgroundJob, phase JP6 PHASE.md D6-12): the alert run, the notice digest and the clean-up of
    /// old read notices. Off in every environment until the owner turns it on (Q6-1); one round runs every IntervalMinutes under the lease of one instance.
    /// Kept in this service as the Donor RecurringChargeSetting is (a recorded deviation of rule 0.11: no shared project is changed in this build).
    /// </summary>
    public class BackgroundJobSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "BackgroundJob";

        /// <summary>Shortest wait between two rounds, in minutes.</summary>
        public const int MinIntervalMinutes = 1;

        /// <summary>Longest wait between two rounds, in minutes (one day).</summary>
        public const int MaxIntervalMinutes = 1440;

        /// <summary>Shortest lease, in minutes.</summary>
        public const int MinLeaseMinutes = 1;

        /// <summary>Longest lease, in minutes.</summary>
        public const int MaxLeaseMinutes = 120;

        /// <summary>Fewest rows of one batch.</summary>
        public const int MinBatchSize = 1;

        /// <summary>Most alerts of one alert batch.</summary>
        public const int MaxAlertBatchSize = 1000;

        /// <summary>Most rows of one clean-up batch.</summary>
        public const int MaxCleanupBatchSize = 10000;

        /// <summary>Fewest batches of one kind per round.</summary>
        public const int MinBatchesPerRound = 1;

        /// <summary>Most batches of one kind per round.</summary>
        public const int MaxBatchesPerRound = 1000;

        /// <summary>Shortest retention of a read notice, in days (D6-15: at least 30).</summary>
        public const int MinNoticeRetentionDays = 30;

        /// <summary>Longest retention of a read notice, in days (ten years).</summary>
        public const int MaxNoticeRetentionDays = 3650;

        /// <summary>Gets or sets a value indicating whether the worker runs at all (false by default and in every committed settings file).</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets a value indicating whether one round also runs right after the start (false by default; a catch-up after a restart).</summary>
        public bool RunOnStart { get; set; }

        /// <summary>Gets or sets the wait between two rounds, in minutes (15 by default); held between MinIntervalMinutes and MaxIntervalMinutes.</summary>
        public int IntervalMinutes { get; set => field = Math.Clamp(value, MinIntervalMinutes, MaxIntervalMinutes); } = 15;

        /// <summary>Gets or sets how long the lease lasts after each renewal, in minutes (10 by default); a crashed instance's lease expires after it.</summary>
        public int LeaseMinutes { get; set => field = Math.Clamp(value, MinLeaseMinutes, MaxLeaseMinutes); } = 10;

        /// <summary>Gets or sets the most alerts of one alert batch (200 by default).</summary>
        public int AlertBatchSize { get; set => field = Math.Clamp(value, MinBatchSize, MaxAlertBatchSize); } = 200;

        /// <summary>Gets or sets the most alert batches of one round (50 by default), a bound on one round's work; the rest is done by the next round.</summary>
        public int MaxAlertBatchesPerRound { get; set => field = Math.Clamp(value, MinBatchesPerRound, MaxBatchesPerRound); } = 50;

        /// <summary>Gets or sets how many days a read notice is kept (180 by default, at least 30).</summary>
        public int NoticeRetentionDays { get; set => field = Math.Clamp(value, MinNoticeRetentionDays, MaxNoticeRetentionDays); } = 180;

        /// <summary>Gets or sets the most rows of one clean-up batch (1,000 by default).</summary>
        public int CleanupBatchSize { get; set => field = Math.Clamp(value, MinBatchSize, MaxCleanupBatchSize); } = 1000;

        /// <summary>Gets or sets the most clean-up batches of one round (20 by default), so a large first clean-up spreads over several rounds.</summary>
        public int MaxCleanupBatchesPerRound { get; set => field = Math.Clamp(value, MinBatchesPerRound, MaxBatchesPerRound); } = 20;
    }
}
