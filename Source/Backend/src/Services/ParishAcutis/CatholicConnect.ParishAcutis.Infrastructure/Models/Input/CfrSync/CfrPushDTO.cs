namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// Input DTO of the push of one source row (ICfrPushService.PushRowAsync). It carries the password of a user row, so it is never logged or serialized.
    /// </summary>
    public class CfrPushRowDTO
    {
        /// <summary>
        /// Gets or sets the row to push.
        /// </summary>
        public CfrSyncSourceResult Row { get; set; } = new();

        /// <summary>
        /// Gets or sets the run the audit row belongs to.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to only build and check the payload: CFR is not called and no audit row is written.
        /// </summary>
        public bool DryRun { get; set; }

        /// <summary>
        /// Gets or sets the reason the row is skipped without building a payload (for example a parent that was not synced), or null to push the row.
        /// </summary>
        public string? SkipMessage { get; set; }
    }

    /// <summary>
    /// Input DTO of the push of one batch of source rows (ICfrPushService.PushBatchAsync): the rows in push order, the run and the dry-run flag.
    /// </summary>
    public class CfrPushBatchDTO
    {
        /// <summary>
        /// Gets or sets the rows to push, in the push order.
        /// </summary>
        public List<CfrSyncSourceResult> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the run the audit rows belong to.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to only build and check the payloads: CFR is not called and no audit row is written.
        /// </summary>
        public bool DryRun { get; set; }
    }
}
