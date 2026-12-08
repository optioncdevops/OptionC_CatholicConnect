namespace CatholicConnect.EDCommon.Infrastructure.Repositories.CfrSync
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICfrSyncRepository, shared by the Event and Donor services.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CfrSync_Manage through IDapperHandler; the signed-in user comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CfrSyncRepository(IDapperHandler dapperHandler, UserContextData userContext): ICfrSyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the CFR sync flags and counts of an organisation and the latest audit rows of the organisation and its primary administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the CFR Sync tab and decide whether a saved user is sent.
        /// Request Flow: ICfrSyncService -> CfrSyncRepository.GetCfrSyncStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The overview, or null when the organisation does not exist.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The overview or null.</returns>
        public async Task<CfrSyncOverviewResult?> GetCfrSyncStatusAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var overview = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncManage, parameters, async grid =>
            {
                var flags = await grid.ReadFirstOrDefaultAsync<CfrSyncOverviewResult>();
                var audit = await grid.ReadAsync<CfrSyncAuditResult>();
                flags?.Audit.AddRange(audit);
                return flags;
            }, CommandType.StoredProcedure);
            return overview;
        }

        /// <summary>
        /// Reads one page of the organisation and its eligible users with the status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab.
        /// Request Flow: ICfrSyncService -> CfrSyncRepository.GetCfrSyncListAsync() -> SQL Server.
        /// Validation Details: None; the validator ran before the action.
        /// Business Logic: Status filter, paging, search and sort happen in SQL; the total count reflects the filter and the search.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The organisation, status tab, paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<CfrSyncListRowResult>> GetCfrSyncListAsync(CfrSyncListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.CfrSync.StatusFilter, (int?)query.Status, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncManage, parameters, async grid => new PagedResult<CfrSyncListRowResult> { Items = [.. await grid.ReadAsync<CfrSyncListRowResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the organisation row and the users a push sends.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the CFR.Sync requests.
        /// Request Flow: ICfrSyncService -> CfrSyncRepository.GetCfrSyncSourceAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One user, the primary administrator or the users still to sync, chosen by the query.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The organisation (null when it does not exist) and the users.
        /// </remarks>
        /// <param name="query">The organisation and which users to read.</param>
        /// <returns>The source data.</returns>
        public async Task<CfrSyncSourceResult> GetCfrSyncSourceAsync(CfrSourceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.CfrSync.TargetUserId, query.UserId, DbType.Int32);
            parameters.Add(Params.CfrSync.PrimaryOnly, query.PrimaryOnly, DbType.Boolean);
            parameters.Add(Params.CfrSync.BatchSize, query.BatchSize, DbType.Int32);
            var source = await dapperHandler.QueryMultipleAsync(StoredProcedure.CfrSyncManage, parameters, async grid => new CfrSyncSourceResult { Organization = await grid.ReadFirstOrDefaultAsync<CfrOrganizationSourceResult>(), Users = [.. await grid.ReadAsync<CfrUserSourceResult>()] }, CommandType.StoredProcedure);
            return source;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes one audit row of a push.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the outcome of a push to CFR.Sync.
        /// Request Flow: ICfrSyncService -> CfrSyncRepository.AddCfrAuditAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; text sizes equal the column sizes.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The audit row.</param>
        /// <returns>The outcome row.</returns>
        public async Task<CfrSyncSaveResult> AddCfrAuditAsync(CfrAuditDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.CfrSync.RunId, input.RunId, DbType.Guid);
            parameters.Add(Params.CfrSync.EntityType, input.EntityType, DbType.AnsiString, size: CfrSyncLimits.EntityTypeMaxLength);
            parameters.Add(Params.CfrSync.Identifier, input.Identifier, DbType.AnsiString, size: CfrSyncLimits.IdentifierMaxLength);
            parameters.Add(Params.CfrSync.DisplayName, input.DisplayName, DbType.String, size: CfrSyncLimits.DisplayNameMaxLength);
            parameters.Add(Params.CfrSync.Success, input.Success, DbType.Boolean);
            parameters.Add(Params.CfrSync.Outcome, input.Outcome, DbType.AnsiString, size: CfrSyncLimits.OutcomeMaxLength);
            parameters.Add(Params.CfrSync.ErrorMessage, input.ErrorMessage, DbType.String, size: CfrSyncLimits.ErrorMessageMaxLength);
            parameters.Add(Params.CfrSync.ProductId, input.ProductId, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<CfrSyncSaveResult>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Enable CFR switch of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch.
        /// Request Flow: ICfrSyncService -> CfrSyncRepository.UpdateCfrEnabledAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Turning it off is ignored by the procedure once the organisation is migrated.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync; the signed-in user comes from UserContextData.
        /// Response Details: The outcome row: 1 or -1 when the organisation does not exist.
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>The outcome row.</returns>
        public async Task<CfrSyncSaveResult> UpdateCfrEnabledAsync(CfrEnableDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.CfrSync.IsEnabled, input.IsEnabled, DbType.Boolean);
            parameters.Add(Params.CfrSync.ProductId, input.ProductId, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<CfrSyncSaveResult>(StoredProcedure.CfrSyncManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
