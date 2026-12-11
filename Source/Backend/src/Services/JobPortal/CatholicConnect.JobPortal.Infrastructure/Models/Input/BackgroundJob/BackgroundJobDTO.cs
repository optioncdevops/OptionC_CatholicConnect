namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.BackgroundJob
{
    /// <summary>
    /// The lease of the background worker (phase JP6, PHASE.md D6-8; usp_AlertRun_Manage 1 and 2): the lease row, the instance that holds it and how long a
    /// taking lasts. Built by BackgroundJobService from the BackgroundJob settings, never from a request.
    /// </summary>
    public class JobLeaseDTO
    {
        /// <summary>
        /// Gets or sets the lease name (JobAlertLimits.LeaseName).
        /// </summary>
        public string Name { get; set; } = JobAlertLimits.LeaseName;

        /// <summary>
        /// Gets or sets the instance (a GUID, the process id and the machine name; at most JobAlertLimits.HolderMaxLength).
        /// </summary>
        public string Holder { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how long the lease lasts after it is taken or renewed, in minutes.
        /// </summary>
        public int LeaseMinutes { get; set; }
    }

    /// <summary>
    /// One batch of the worker under the lease (usp_AlertRun_Manage 3, the alert batch): the lease and the most alerts it claims.
    /// </summary>
    public class JobBatchDTO: JobLeaseDTO
    {
        /// <summary>
        /// Gets or sets the most alerts (3), accounts (4) or rows (5) of the batch.
        /// </summary>
        public int BatchSize { get; set; }
    }

    /// <summary>
    /// One mail batch (usp_AlertRun_Manage 4, D6-13): the lease, the most accounts and the age limit of the notices that are mailed.
    /// </summary>
    public class MailBatchDTO: JobBatchDTO
    {
        /// <summary>
        /// Gets or sets the age limit of the notices that are mailed, in hours.
        /// </summary>
        public int MaxAgeHours { get; set; }
    }

    /// <summary>
    /// One clean-up batch (usp_AlertRun_Manage 5, D6-15): the lease, the most rows and the retention of the read notices.
    /// </summary>
    public class CleanupBatchDTO: JobBatchDTO
    {
        /// <summary>
        /// Gets or sets how many days a read notice is kept.
        /// </summary>
        public int RetentionDays { get; set; }
    }
}
