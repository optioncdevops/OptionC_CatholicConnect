namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CfrSyncQueue
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICfrSyncQueueRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_CfrSyncQueue_Manage through IDapperHandler; the user who asked comes from UserContextData (the background worker has none and never queues); only Result DTOs leave this layer.
    /// </summary>
    public class CfrSyncQueueRepository(IDapperHandler dapperHandler, UserContextData userContext): ICfrSyncQueueRepository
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
        public async Task<PagedResult<CfrSyncQueueResult>> GetCfrSyncQueueListAsync(CfrSyncQueueQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.StatusId, (byte?)query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncQueueManage, parameters, async grid => new PagedResult<CfrSyncQueueResult>
            {
                Items = [.. await grid.ReadAsync<CfrSyncQueueResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Queues one parish.
        /// </summary>
        /// <remarks>
        /// Purpose: A save of a parish or of one of its users, or the Queue action of the page, asks for a CFR sync.
        /// Request Flow: ParishService, UserService or CfrSyncQueueService -> ICfrSyncQueueRepository.AddCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A mission parish is queued as its main parish; the waiting row of the parish is raised to a new version, otherwise a row is added; the requesting user is the signed-in user (UserContextData), never a value of the request.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.One (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when queued, 0 when the parish is unknown or deleted.
        /// </remarks>
        /// <param name="parishId">The parish (or mission parish) identifier.</param>
        /// <returns>The rows affected.</returns>
        public async Task<int> AddCfrSyncQueueAsync(int parishId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.ParishId, parishId, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.RequestedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Queues every live parish that was never accepted by CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue Pending action of the page: the first load of the parishes that exist today.
        /// Request Flow: ICfrSyncQueueService.QueueCfrSyncPendingAsync() -> ICfrSyncQueueRepository.AddPendingCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row for every live main parish of a live diocese with no successful push and no waiting row; set-based; the requesting user is the signed-in user (UserContextData).
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Two (add pending) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows queued.
        /// </remarks>
        /// <returns>The number of parishes queued.</returns>
        public async Task<int> AddPendingCfrSyncQueueAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.RequestedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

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
        public async Task<List<CfrSyncQueueItemResult>> ClaimCfrSyncQueueAsync(int maxRows, int lockSeconds)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.MaxRows, maxRows, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.LockSeconds, lockSeconds, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CfrSyncQueueItemResult>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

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
        public async Task<int> CompleteCfrSyncQueueAsync(long id, int version)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.Id, id, DbType.Int64);
            parameters.Add(Params.CfrSyncBacklog.Version, version, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Records a failed attempt.
        /// </summary>
        /// <remarks>
        /// Purpose: The worker could not push a parish.
        /// Request Flow: ICfrSyncQueueProcessor.ProcessDueAsync() -> ICfrSyncQueueRepository.FailCfrSyncQueueAsync() -> SQL Server.
        /// Validation Details: None; the processor cut the reason to the column size.
        /// Business Logic: Attempts + 1, the next try after the delay, or the row is given up; a row asked for again meanwhile is only freed.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncQueueManage with ActionId DefaultNumber.Five (fail) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the row was updated.
        /// </remarks>
        /// <param name="input">The row, its version, the reason, the delay and the give-up flag.</param>
        /// <returns>The rows affected.</returns>
        public async Task<int> FailCfrSyncQueueAsync(CfrSyncQueueFailureDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.Id, input.Id, DbType.Int64);
            parameters.Add(Params.CfrSyncBacklog.Version, input.Version, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.Reason, input.Reason, DbType.String, size: CfrSyncQueueLimits.ReasonMaxLength);
            parameters.Add(Params.CfrSyncBacklog.DelayMinutes, input.DelayMinutes, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.GiveUp, input.GiveUp, DbType.Boolean);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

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
        public async Task<int> RequeueCfrSyncQueueAsync(long id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.CfrSyncBacklog.Id, id, DbType.Int64);
            parameters.Add(Params.CfrSyncBacklog.RequestedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncQueueManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion PUT Methods
    }
}
