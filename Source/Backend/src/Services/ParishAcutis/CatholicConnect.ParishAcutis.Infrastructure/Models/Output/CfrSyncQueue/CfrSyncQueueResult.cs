namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CfrSyncQueue
{
    /// <summary>
    /// The narrowest output of the queue: a row, its parish and how often it failed. The base of the claim result and of the list result.
    /// </summary>
    public class CfrSyncQueueBaseResult
    {
        /// <summary>
        /// Gets or sets the id of the queue row.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the main parish to push (dbo.Parish.Id).
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets how many attempts failed so far.
        /// </summary>
        public int Attempts { get; set; }
    }

    /// <summary>
    /// A row the worker claimed (ParishAcutis.usp_CfrSyncQueue_Manage ActionId 3).
    /// </summary>
    public class CfrSyncQueueItemResult: CfrSyncQueueBaseResult
    {
        /// <summary>
        /// Gets or sets the version of the row (raised by every new request for the same parish).
        /// </summary>
        public int Version { get; set; }
    }

    /// <summary>
    /// One row of the CFR Sync Queue page (ParishAcutis.usp_CfrSyncQueue_Manage ActionId 6). Never holds a password or a personal value.
    /// </summary>
    public class CfrSyncQueueResult: CfrSyncQueueBaseResult
    {
        /// <summary>
        /// Gets or sets the name of the parish.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code of the parish.
        /// </summary>
        public string? ParishCode { get; set; }

        /// <summary>
        /// Gets or sets the name of the diocese of the parish.
        /// </summary>
        public string? DioceseName { get; set; }

        /// <summary>
        /// Gets or sets the status: 0 Waiting, 1 GivenUp (CfrSyncQueueStatus).
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) the worker tries the row next.
        /// </summary>
        public DateTime NextAttemptAt { get; set; }

        /// <summary>
        /// Gets or sets the short reason of the last failure, or null.
        /// </summary>
        public string? LastError { get; set; }

        /// <summary>
        /// Gets or sets the Acutis user whose action queued the row, or null.
        /// </summary>
        public int? RequestedBy { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) the row was queued.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) the row last changed, or null.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
