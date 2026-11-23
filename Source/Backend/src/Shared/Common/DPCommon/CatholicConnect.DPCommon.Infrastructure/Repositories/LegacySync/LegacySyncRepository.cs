namespace CatholicConnect.DPCommon.Infrastructure.Repositories.LegacySync
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILegacySyncRepository (owner decisions O16 to O18): runs the dbo.usp_LegacySync_* procedures of script 156 and the
    /// dbo.usp_LegacySyncQueue_* procedures of script 157 through IDapperHandler. No audit column is written: the links and the queue are system data written
    /// after the user's own save, also by the background worker, which has no signed-in user.
    /// </summary>
    public class LegacySyncRepository(IDapperHandler dapperHandler): ILegacySyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one diocese with its administrator and its legacy link.
        /// </summary>
        /// <remarks>
        /// Purpose: The values the legacy diocese is created or updated from, and whether it is linked, closed or deleted.
        /// Request Flow: ILegacySyncService -> ILegacySyncRepository.GetDioceseAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncGetDiocese with Params.Common.DioceseId (seeks on primary keys) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese, or null.</returns>
        public async Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<LegacySyncDioceseResult>(StoredProcedure.LegacySyncGetDiocese, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one parish with its legacy link and its diocese's legacy id.
        /// </summary>
        /// <remarks>
        /// Purpose: The values the legacy parish is created or updated from, whether it is a mission parish, linked or deleted.
        /// Request Flow: ILegacySyncService -> ILegacySyncRepository.GetParishAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncGetParish with Params.Common.ParishId through IDapperHandler.QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>The parish, or null.</returns>
        public async Task<LegacySyncParishResult?> GetParishAsync(int parishId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, parishId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<LegacySyncParishResult>(StoredProcedure.LegacySyncGetParish, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one account with the legacy diocese of its diocese and its own legacy login.
        /// </summary>
        /// <remarks>
        /// Purpose: What the account's own legacy login is created or updated from, and whether it may have one.
        /// Request Flow: ILegacySyncService.SyncUserAsync() -> ILegacySyncRepository.GetUserAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncGetUser with Params.LegacySync.UserId through IDapperHandler.QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null.</returns>
        public async Task<LegacySyncUserResult?> GetUserAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.UserId, userId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<LegacySyncUserResult>(StoredProcedure.LegacySyncGetUser, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the legacy logins in use, of every legacy diocese, whose account may no longer use them.
        /// </summary>
        /// <remarks>
        /// Purpose: The logins the background sweep disables (account deleted, inactive, locked, without Diocese portal access, moved, or in a deleted or
        /// closed diocese).
        /// Request Flow: ILegacySyncService.DisableRemovedUsersAsync() -> ILegacySyncRepository.GetRemovedUsersAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncGetRemovedUsers (the logins in use through IX_LegacyUserXref_LegacyDioceseId) through IDapperHandler.QueryAsync.
        /// </remarks>
        /// <param name="maxRows">The most rows to read.</param>
        /// <returns>The logins, by account id.</returns>
        public async Task<List<LegacySyncRemovedUserResult>> GetRemovedUsersAsync(int maxRows)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.MaxRows, maxRows, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<LegacySyncRemovedUserResult>(StoredProcedure.LegacySyncGetRemovedUsers, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Asks for a copy of a diocese or parish to the legacy system.
        /// </summary>
        /// <remarks>
        /// Purpose: The save answers at once; the background worker makes the legacy call.
        /// Request Flow: ILegacySyncQueueService.EnqueueAsync() -> ILegacySyncRepository.EnqueueAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueAdd (UX_LegacySyncQueue_Open keeps one waiting row per kind and row) through IDapperHandler.QuerySingleAsync.
        /// </remarks>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>The rows changed (1).</returns>
        public async Task<int> EnqueueAsync(LegacySyncKind kind, int entityId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.LegacySync.EntityId, entityId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncQueueAdd, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Adds a parish row for every live main parish of the diocese without a legacy link and without a waiting row.
        /// </summary>
        /// <remarks>
        /// Purpose: Copy the parishes of an Excel import, or of a diocese linked late, in one set-based statement.
        /// Request Flow: ILegacySyncQueueService.EnqueuePendingParishesAsync() / ILegacySyncService.SyncDioceseAsync() -> ILegacySyncRepository.EnqueuePendingParishesAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueAddPendingParishes (IX_Parish_List seek, anti-joins on PK_LegacyParishXref and UX_LegacySyncQueue_Open) through IDapperHandler.QuerySingleAsync.
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of rows added.</returns>
        public async Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncQueueAddPendingParishes, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Takes and claims due queue rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The work of one round of the background worker.
        /// Request Flow: ILegacySyncProcessor.ProcessDueAsync() -> ILegacySyncRepository.ClaimAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueClaim (IX_LegacySyncQueue_Due, UPDLOCK and READPAST) through IDapperHandler.QueryAsync.
        /// </remarks>
        /// <param name="maxRows">The most rows to take.</param>
        /// <param name="lockSeconds">How long the claim lasts.</param>
        /// <returns>The claimed rows.</returns>
        public async Task<List<LegacySyncQueueItemResult>> ClaimAsync(int maxRows, int lockSeconds)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.MaxRows, maxRows, DbType.Int32);
            parameters.Add(Params.LegacySync.LockSeconds, lockSeconds, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<LegacySyncQueueItemResult>(StoredProcedure.LegacySyncQueueClaim, parameters, CommandType.StoredProcedure)];
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the legacy link of a live diocese that has none, with the administrator's own legacy login.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the ids the legacy CreateDiocese answered (dbo.LegacyDioceseXref and the administrator's dbo.LegacyUserXref row, one transaction).
        /// Request Flow: ILegacySyncService.SyncDioceseAsync() -> ILegacySyncRepository.SaveDioceseLinkAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncSetDioceseLink through IDapperHandler.QuerySingleAsync and returns its LinkResult.
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="link">The legacy diocese id and the administrator's legacy login.</param>
        /// <returns>1 stored, 0 not stored, -1 legacy diocese or login used by another row.</returns>
        public async Task<int> SaveDioceseLinkAsync(int dioceseId, LegacyDioceseLink link)
        {
            ArgumentNullException.ThrowIfNull(link);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacyDioceseId, link.LegacyDioceseId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacySiteLoginId, link.LegacySiteLoginId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacyUserId, link.LegacyUserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncSetDioceseLink, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Stores the legacy link of a live parish that has none.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the id the legacy CreateParish answered (dbo.LegacyParishXref).
        /// Request Flow: ILegacySyncService.SyncParishAsync() -> ILegacySyncRepository.SaveParishLinkAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncSetParishLink through IDapperHandler.QuerySingleAsync and returns its LinkResult.
        /// </remarks>
        /// <param name="parishId">The parish identifier.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <returns>1 stored, 0 not stored, -1 legacy parish used by another parish.</returns>
        public async Task<int> SaveParishLinkAsync(int parishId, int legacyParishId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, parishId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacyParishId, legacyParishId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncSetParishLink, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Stores or replaces the own legacy login of a live account.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the login the legacy SyncUser answered (dbo.LegacyUserXref, SyncedAt = now, DisabledAt cleared).
        /// Request Flow: ILegacySyncService.SyncUserAsync() -> ILegacySyncRepository.SaveUserLinkAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncSetUserLink through IDapperHandler.QuerySingleAsync and returns its LinkResult.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacyDioceseId">The legacy diocese of the login.</param>
        /// <param name="link">The legacy login.</param>
        /// <returns>1 stored, 0 no such live account, -1 legacy login used by another account.</returns>
        public async Task<int> SaveUserLinkAsync(int userId, int legacyDioceseId, LegacyUserLink link)
        {
            ArgumentNullException.ThrowIfNull(link);
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.UserId, userId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacyDioceseId, legacyDioceseId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacySiteLoginId, link.LegacySiteLoginId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacyUserId, link.LegacyUserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncSetUserLink, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Marks the legacy login of an account as disabled.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember that the legacy system confirmed the disable, so the login is not sent again (and may be re-enabled by Catholic Connect later).
        /// Request Flow: ILegacySyncService.DisableRemovedUsersAsync() -> ILegacySyncRepository.SetUserDisabledAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncSetUserDisabled through IDapperHandler.QuerySingleAsync and returns its RowsAffected.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID of the login.</param>
        /// <returns>The rows changed.</returns>
        public async Task<int> SetUserDisabledAsync(int userId, int legacySiteLoginId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.LegacySync.UserId, userId, DbType.Int32);
            parameters.Add(Params.LegacySync.LegacySiteLoginId, legacySiteLoginId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncSetUserDisabled, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends a claimed queue row that was done or needs nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove the row, unless the same copy was asked for again while the worker ran (then the row is freed and runs again).
        /// Request Flow: ILegacySyncProcessor.ProcessDueAsync() -> ILegacySyncRepository.CompleteAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueComplete through IDapperHandler.QuerySingleAsync.
        /// </remarks>
        /// <param name="id">The queue row identifier.</param>
        /// <param name="version">The version the row had when it was claimed.</param>
        /// <returns>1 removed, 0 kept for another run.</returns>
        public async Task<int> CompleteAsync(long id, int version)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Id, id, DbType.Int64);
            parameters.Add(Params.LegacySync.Version, version, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncQueueComplete, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a failed attempt of a claimed queue row.
        /// </summary>
        /// <remarks>
        /// Purpose: Try again after the delay, or give the row up (Status 1, kept for the administrator).
        /// Request Flow: ILegacySyncProcessor.ProcessDueAsync() -> ILegacySyncRepository.FailAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueFail through IDapperHandler.QuerySingleAsync.
        /// </remarks>
        /// <param name="failure">The row, its claimed version, the reason, the delay and whether to give up.</param>
        /// <returns>The rows changed.</returns>
        public async Task<int> FailAsync(LegacySyncQueueFailureDTO failure)
        {
            ArgumentNullException.ThrowIfNull(failure);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Id, failure.Id, DbType.Int64);
            parameters.Add(Params.LegacySync.Version, failure.Version, DbType.Int32);
            parameters.Add(Params.LegacySync.Reason, failure.Reason, DbType.String, size: LegacySyncQueueLimits.ReasonMaxLength);
            parameters.Add(Params.LegacySync.DelayMinutes, failure.DelayMinutes, DbType.Int32);
            parameters.Add(Params.LegacySync.GiveUp, failure.GiveUp, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncQueueFail, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
