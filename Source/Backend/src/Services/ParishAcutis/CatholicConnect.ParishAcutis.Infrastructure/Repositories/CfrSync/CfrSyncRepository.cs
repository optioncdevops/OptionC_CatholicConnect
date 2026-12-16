namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CfrSync
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICfrSyncRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_CfrSync_Manage through IDapperHandler; the user who triggered a run comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CfrSyncRepository(IDapperHandler dapperHandler, UserContextData userContext): ICfrSyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the entities per entity type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the overview at the top of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncStatusAsync() -> ICfrSyncRepository.GetCfrSyncStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The latest non-dry audit row of an entity decides its status; the four entity types are always returned.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.One (status) through IDapperHandler.QueryAsync.
        /// Response Details: One row per entity type: Diocese, Parish, Mission, User.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entity types are counted.</param>
        /// <returns>The counts.</returns>
        public async Task<List<CfrSyncEntityCountResult>> GetCfrSyncStatusAsync(CfrSyncKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.CfrSync.Kind, (byte)kind, DbType.Byte);
            var counts = await dapperHandler.QueryAsync<CfrSyncEntityCountResult>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return [.. counts];
        }

        /// <summary>
        /// Reads one page of the entities with the status of their latest push.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filters as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Two (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CfrSyncListResult.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entities are listed.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CfrSyncListResult>> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.CfrSync.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityTypeId, (byte?)query.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSync.StatusId, (byte?)query.Status, DbType.Byte);
            parameters.Add(Params.CfrSync.OrganizationsOnly, query.OrganizationsOnly, DbType.Boolean);
            parameters.Add(Params.CfrSync.UsersOnly, query.UsersOnly, DbType.Boolean);
            parameters.Add(Params.CfrSync.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncManage, parameters, async grid => new PagedResult<CfrSyncListResult>
            {
                Items = [.. await grid.ReadAsync<CfrSyncListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the rows to push next, in the push order, with the password of the user rows.
        /// </summary>
        /// <remarks>
        /// Purpose: One bounded batch of a run, and the rows of a retry.
        /// Request Flow: ICfrSyncService.RunCfrSyncAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() -> SQL Server.
        /// Validation Details: None; the service built the query from a validated request.
        /// Business Logic: The cursor and the scope pick the rows; every row carries the remaining count; the password is decrypted in SQL Server and only on user rows.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Three (source) through IDapperHandler.QueryAsync.
        /// Response Details: At most BatchSize rows; empty when nothing remains.
        /// </remarks>
        /// <param name="query">The scope, the cursor and the batch size.</param>
        /// <returns>The rows.</returns>
        public async Task<List<CfrSyncSourceResult>> GetCfrSyncSourceAsync(CfrSyncSourceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.CfrSync.Kind, (byte)query.Kind, DbType.Byte);
            parameters.Add(Params.CfrSync.Scope, (byte)query.Scope, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityTypeId, (byte?)query.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityId, query.EntityId, DbType.Int32);
            parameters.Add(Params.CfrSync.IncludeUsers, query.IncludeUsers, DbType.Boolean);
            parameters.Add(Params.CfrSync.UsersOnly, query.UsersOnly, DbType.Boolean);
            parameters.Add(Params.CfrSync.PendingOnly, query.PendingOnly, DbType.Boolean);
            parameters.Add(Params.CfrSync.BatchSize, query.BatchSize, DbType.Int32);
            parameters.Add(Params.CfrSync.AfterStage, (byte?)query.AfterStage, DbType.Byte);
            parameters.Add(Params.CfrSync.AfterOrgId, query.AfterOrgId, DbType.Int32);
            parameters.Add(Params.CfrSync.AfterEntityId, query.AfterEntityId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CfrSyncSourceResult>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the audit history of one entity, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history of a row on the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncAuditAsync() -> ICfrSyncRepository.GetCfrSyncAuditAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A bounded list of CfrSyncLimits.AuditHistoryMaxRows rows; an administrator row lists every organisation he administers.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Five (history) through IDapperHandler.QueryAsync.
        /// Response Details: The audit rows; never a password.
        /// </remarks>
        /// <param name="query">The entity type and id.</param>
        /// <returns>The audit rows.</returns>
        public async Task<List<CfrSyncAuditResult>> GetCfrSyncAuditAsync(CfrSyncAuditQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.CfrSync.EntityTypeId, (byte)query.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityId, query.EntityId, DbType.Int32);
            parameters.Add(Params.Common.PageSize, CfrSyncLimits.AuditHistoryMaxRows, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CfrSyncAuditResult>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads one page of the history of every real push of the kind, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history page of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncHistoryAsync() -> ICfrSyncRepository.GetCfrSyncHistoryAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A dry run is never listed; paging, search, sort and filters happen in SQL and the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Six (history page) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CfrSyncAuditResult; never a password.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entity types are listed.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CfrSyncAuditResult>> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.CfrSync.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityTypeId, (byte?)query.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSync.StatusId, (byte?)query.Status, DbType.Byte);
            parameters.Add(Params.CfrSync.RunId, query.RunId, DbType.Guid);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncManage, parameters, async grid => new PagedResult<CfrSyncAuditResult>
            {
                Items = [.. await grid.ReadAsync<CfrSyncAuditResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes one audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the result of one push or skip.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrSyncRepository.AddCfrSyncAuditAsync() -> SQL Server.
        /// Validation Details: None; the service cut every text to the column size.
        /// Business Logic: The user who triggered the run is the signed-in user (UserContextData), never a value of the DTO.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Four (audit) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The id of the new audit row.
        /// </remarks>
        /// <param name="input">The audit row.</param>
        /// <returns>The id of the new audit row.</returns>
        public async Task<long> AddCfrSyncAuditAsync(CfrAuditDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.CfrSync.RunId, input.RunId, DbType.Guid);
            parameters.Add(Params.CfrSync.EntityTypeId, (byte)input.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSync.EntityId, input.EntityId, DbType.Int32);
            parameters.Add(Params.CfrSync.ParentDioceseId, input.ParentDioceseId, DbType.Int32);
            parameters.Add(Params.CfrSync.Identifier, input.Identifier, DbType.AnsiString, size: CfrSyncLimits.IdentifierMaxLength);
            parameters.Add(Params.CfrSync.DisplayName, input.DisplayName, DbType.String, size: CfrSyncLimits.DisplayNameMaxLength);
            parameters.Add(Params.CfrSync.Success, input.Success, DbType.Boolean);
            parameters.Add(Params.CfrSync.Outcome, input.Outcome, DbType.AnsiString, size: CfrSyncLimits.OutcomeMaxLength);
            parameters.Add(Params.CfrSync.ErrorCode, input.ErrorCode, DbType.AnsiString, size: CfrSyncLimits.ErrorCodeMaxLength);
            parameters.Add(Params.CfrSync.ErrorMessage, input.ErrorMessage, DbType.String, size: CfrSyncLimits.ErrorMessageMaxLength);
            parameters.Add(Params.CfrSync.DryRun, input.DryRun, DbType.Boolean);
            parameters.Add(Params.CfrSync.TriggeredBy, userContext.UserId, DbType.Int32);
            long id = await dapperHandler.ExecuteScalarAsync<long>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return id;
        }

        #endregion POST Methods
    }
}
