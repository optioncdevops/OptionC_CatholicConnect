namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSyncQueue
{
    /// <summary>
    /// Service contract of the CFR sync queue of the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Reads the queue for the CFR Sync Queue page, queues one parish or every parish not yet synced, queues a given-up row again, and is the one call a save of a parish or of
    ///   one of its users makes to ask for a CFR sync in the background.
    /// </summary>
    public interface ICfrSyncQueueService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync Queue page.
        /// Request Flow: CfrSyncQueueController.GetCfrSyncQueue() -> ICfrSyncQueueService.GetCfrSyncQueueAsync() -> ICfrSyncQueueRepository.GetCfrSyncQueueListAsync().
        /// Validation Details: CfrSyncQueueQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search, sort and the status filter happen in SQL.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.GetCfrSyncQueueListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult of CfrSyncQueueResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCfrSyncQueueAsync(CfrSyncQueueQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Queues one parish for the background CFR sync.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue button of the page.
        /// Request Flow: CfrSyncQueueController.QueueCfrSyncParish() -> ICfrSyncQueueService.QueueCfrSyncParishAsync() -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Validation Details: CfrSyncQueueParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A mission parish is queued as its main parish; an unknown or deleted parish answers NotFound.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Response Details: Success with "Queued For CFR Sync."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> QueueCfrSyncParishAsync(CfrSyncQueueParishDTO input);

        /// <summary>
        /// Queues every live parish that was never accepted by CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue Pending button of the page.
        /// Request Flow: CfrSyncQueueController.QueueCfrSyncPending() -> ICfrSyncQueueService.QueueCfrSyncPendingAsync() -> ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One set-based call; parishes already waiting are not queued twice.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync().
        /// Response Details: Success with "Pending Parishes Queued For CFR Sync." and the number queued; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the number of parishes queued.</returns>
        Task<ResultArgs> QueueCfrSyncPendingAsync();

        /// <summary>
        /// Asks for a CFR sync of a parish in the background after a save.
        /// </summary>
        /// <remarks>
        /// Purpose: A save of a parish or of a user of a parish does not wait for CFR: it only writes a queue row.
        /// Request Flow: ParishService or UserService -> ICfrSyncQueueService.QueueParishAfterSaveAsync() -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Validation Details: None; the caller already saved.
        /// Business Logic: Never throws and never changes the answer of the save: a failure is logged and the parish can be queued again on the page.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.AddCfrSyncQueueAsync().
        /// Response Details: True when a row was queued.
        /// </remarks>
        /// <param name="parishId">The parish (or mission parish) identifier.</param>
        /// <returns>True when the parish was queued.</returns>
        Task<bool> QueueParishAfterSaveAsync(int parishId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Queues a given-up row again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a given-up row.
        /// Request Flow: CfrSyncQueueController.RetryCfrSyncQueueItem() -> ICfrSyncQueueService.RetryCfrSyncQueueItemAsync() -> ICfrSyncQueueRepository.RequeueCfrSyncQueueAsync().
        /// Validation Details: CfrSyncQueueRetryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only a given-up row of a parish with no waiting row; anything else answers Conflict.
        /// Repository Interaction: Calls ICfrSyncQueueRepository.RequeueCfrSyncQueueAsync().
        /// Response Details: Success with "Queued Again For CFR Sync."; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The queue row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RetryCfrSyncQueueItemAsync(CfrSyncQueueRetryDTO input);

        #endregion PUT Methods
    }
}
