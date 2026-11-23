namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.LegacySync
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILegacySyncRepository (owner decisions O16 to O18): runs dbo.usp_LegacySync_GetDiocese and _SetDioceseLink (script
    /// 156) and dbo.usp_LegacySyncQueue_Add and _AddPendingParishes (script 157) through IDapperHandler. No audit column is written: the link and the queue are
    /// system data written after the user's own save.
    /// </summary>
    public class LegacySyncRepository(IDapperHandler dapperHandler): ILegacySyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one diocese with its administrator and its legacy link.
        /// </summary>
        /// <remarks>
        /// Purpose: The values the legacy diocese is created from, and whether it is linked or deleted.
        /// Request Flow: ILegacySyncService.SyncDioceseAsync() -> ILegacySyncRepository.GetDioceseAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncGetDiocese with Params.Common.DioceseId through IDapperHandler.QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese, or null.</returns>
        public async Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<LegacySyncDioceseResult>(StoredProcedure.LegacySyncGetDiocese, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Asks for a copy to the legacy system by the background worker.
        /// </summary>
        /// <remarks>
        /// Purpose: The save answers at once; the worker of the Diocese API makes the legacy call.
        /// Request Flow: ILegacySyncService.SyncDioceseAsync() / QueueAsync() -> ILegacySyncRepository.EnqueueAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueAdd through IDapperHandler.QuerySingleAsync.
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
        /// Queues every live main parish of the diocese without a legacy link and without a waiting row.
        /// </summary>
        /// <remarks>
        /// Purpose: After a diocese is linked inline, its parishes made before follow through the worker.
        /// Request Flow: ILegacySyncService.SyncDioceseAsync() -> ILegacySyncRepository.EnqueuePendingParishesAsync() -> SQL Server.
        /// Repository Interaction: Runs StoredProcedure.LegacySyncQueueAddPendingParishes through IDapperHandler.QuerySingleAsync.
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of rows added.</returns>
        public async Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.LegacySyncQueueAddPendingParishes, parameters, CommandType.StoredProcedure);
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

        #endregion PUT Methods
    }
}
