namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CfrSyncQueue
{
    /// <summary>
    /// Repository interface for the CFR sync queue of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_CfrSyncQueue_Manage calls used by CfrSyncQueueService, ParishService, UserService and CfrSyncQueueProcessor; only Result DTOs leave this layer.
    /// </summary>
    public interface ICfrSyncQueueRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync Queue page.
        /// Request Flow: ICfrSyncQueueService.GetCfrSyncQueueAsync() -> ICfrSyncQueueRepository.GetCfrSyncQueueListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and status filter as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Six (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CfrSyncQueueResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CfrSyncQueueResult>> GetCfrSyncQueueListAsync(CfrSyncQueueQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Queues one parish.
        /// </summary>
        /// <remarks>
        /// Purpose: A save of a parish or of one of its users, or the Queue action of the page, asks for a CFR sync.
        /// Request Flow: ParishService, UserService or CfrSyncQueueService -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A mission parish is queued as its main parish; the waiting row of the parish is raised to a new version, otherwise a row is added; the requesting user is the signed-in user (UserContextData).
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.One (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when queued, 0 when the parish is unknown or deleted.
        /// </remarks>
        /// <param name="parishId">The parish (or mission parish) identifier.</param>
        /// <returns>The rows affected.</returns>
        Task<int> AddCfrSyncQueueAsync(int parishId);

        /// <summary>
        /// Queues every live parish that was never accepted by CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue Pending action of the page: the first load of the parishes that exist today.
        /// Request Flow: ICfrSyncQueueService.QueueCfrSyncPendingAsync() -> ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row for every live main parish of a live diocese with no successful push and no waiting row; set-based.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Two (add pending) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows queued.
        /// </remarks>
        /// <returns>The number of parishes queued.</returns>
        Task<int> AddPendingCfrSyncQueueAsync();

        /// <summary>
        /// Takes the due rows for the worker.
        /// </summary>
        /// <remarks>
        /// Purpose: The claim of one round of the worker.
        /// Request Flow: ICfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository.ClaimCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Due, unclaimed rows only (UPDLOCK, READPAST, so two workers never take one row); they are claimed for the given seconds.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Three (claim) through IDapperHandler.QueryAsync.
        /// Response Details: At most maxRows rows; empty when nothing is due.
        /// </remarks>
        /// <param name="maxRows">The most rows to take.</param>
        /// <param name="lockSeconds">The seconds the claim holds the rows.</param>
        /// <returns>The claimed rows.</returns>
        Task<List<CfrSyncQueueItemResult>> ClaimCfrSyncQueueAsync(int maxRows, int lockSeconds);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Ends a row that was pushed.
        /// </summary>
        /// <remarks>
        /// Purpose: The worker is done with a parish.
        /// Request Flow: ICfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository.CompleteCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row is removed only when nobody asked again meanwhile (same version); otherwise it is freed and runs again with the newest data.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Four (complete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the row was removed.
        /// </remarks>
        /// <param name="id">The queue row.</param>
        /// <param name="version">The version the worker saw.</param>
        /// <returns>The rows affected.</returns>
        Task<int> CompleteCfrSyncQueueAsync(long id, int version);

        /// <summary>
        /// Records a failed attempt.
        /// </summary>
        /// <remarks>
        /// Purpose: The worker could not push a parish.
        /// Request Flow: ICfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository.FailCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Attempts + 1, the next try after the delay, or the row is given up; a row asked for again meanwhile is only freed.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Five (fail) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the row was updated.
        /// </remarks>
        /// <param name="input">The row, its version, the reason, the delay and the give-up flag.</param>
        /// <returns>The rows affected.</returns>
        Task<int> FailCfrSyncQueueAsync(CfrSyncQueueFailureDTO input);

        /// <summary>
        /// Puts a given-up row back in the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry action of the page.
        /// Request Flow: ICfrSyncQueueService.RetryCfrSyncQueueItemAsync() -> ICfrSyncQueueRepository.RequeueCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a given-up row of a parish with no waiting row; the requesting user is the signed-in user (UserContextData).
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Seven (requeue) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the row is waiting again, 0 otherwise.
        /// </remarks>
        /// <param name="id">The queue row.</param>
        /// <returns>The rows affected.</returns>
        Task<int> RequeueCfrSyncQueueAsync(long id);

        #endregion PUT Methods
    }
}
