namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSyncQueue
{
    /// <summary>
    /// Query DTO of the CFR sync queue list: paging, search and sort of PagedQueryDTO plus a status filter. Bound from the query string of CfrSyncQueueController.GetCfrSyncQueue.
    /// </summary>
    public class CfrSyncQueueQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the status to list (Waiting or GivenUp), or null for all.
        /// </summary>
        public CfrSyncQueueStatus? Status { get; set; }
    }

    /// <summary>
    /// Input DTO to queue one parish. Bound from the JSON body of CfrSyncQueueController.QueueCfrSyncParish. The caller is never part of the request (it is the signed-in user).
    /// </summary>
    public class CfrSyncQueueParishDTO
    {
        /// <summary>
        /// Gets or sets the Catholic Connect id of the parish (dbo.Parish.Id); a mission parish is queued as its main parish.
        /// </summary>
        public int ParishId { get; set; }
    }

    /// <summary>
    /// Input DTO to queue a given-up row again. Bound from the JSON body of CfrSyncQueueController.RetryCfrSyncQueueItem.
    /// </summary>
    public class CfrSyncQueueRetryDTO
    {
        /// <summary>
        /// Gets or sets the id of the queue row (ParishAcutis.CfrSyncQueue.Id).
        /// </summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// What the worker tells the queue when one attempt failed. Built by the worker, never bound from a request.
    /// </summary>
    public class CfrSyncQueueFailureDTO
    {
        /// <summary>
        /// Gets or sets the id of the queue row.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the version of the row the worker saw (a row asked for again meanwhile is only freed).
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Gets or sets the short reason kept with the row (no personal data).
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the minutes until the next attempt.
        /// </summary>
        public int DelayMinutes { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row is given up (Status GivenUp) instead of tried again.
        /// </summary>
        public bool GiveUp { get; set; }
    }
}
