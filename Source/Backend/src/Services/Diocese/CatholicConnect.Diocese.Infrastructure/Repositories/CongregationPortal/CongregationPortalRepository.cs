namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationPortalRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPortal_Manage through IDapperHandler with the scope of the token (UserContextData: congregation, province, house); only Result DTOs leave this layer.
    /// </summary>
    public class CongregationPortalRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationPortalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the Congregation portal.
        /// Request Flow: PortalDashboardService.GetDashboardAsync() -> CongregationPortalRepository.GetDashboardAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The scope is the token's congregation, province (0 = none) and house (0 = none, a Provincial).
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts (zeros when nothing is in scope).
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<PortalDashboardResult> GetDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            var dashboard = await dapperHandler.QueryFirstOrDefaultAsync<PortalDashboardResult>(StoredProcedure.CongregationPortalManage, parameters, CommandType.StoredProcedure);
            return dashboard ?? new PortalDashboardResult();
        }

        /// <summary>
        /// Reads one page of the presences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page of the portal and the diocese drop-down of every module.
        /// Request Flow: PortalPresenceService.GetPresenceListAsync() -> CongregationPortalRepository.GetPresenceListAsync() -> SQL Server.
        /// Validation Details: None; PortalPresenceQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; the scope is the token's.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalPresenceListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalPresenceListResult>> GetPresenceListAsync(PortalPresenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalManage, parameters, async grid => new PagedResult<PortalPresenceListResult>
            {
                Items = [.. await grid.ReadAsync<PortalPresenceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The presence card of the Dioceses page.
        /// Request Flow: PortalPresenceService.GetPresenceByIdAsync() -> CongregationPortalRepository.GetPresenceByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A presence of another congregation, province or (Local Superior) another house's presence is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The presence, or null.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null when it is not in scope.</returns>
        public async Task<PortalPresenceResult?> GetPresenceByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var presence = await dapperHandler.QueryFirstOrDefaultAsync<PortalPresenceResult>(StoredProcedure.CongregationPortalManage, parameters, CommandType.StoredProcedure);
            return presence;
        }

        /// <summary>
        /// Reads the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: PortalHouseService.GetHouseOptionsAsync() -> CongregationPortalRepository.GetHouseOptionsAsync() -> SQL Server.
        /// Validation Details: None; PortalHouseOptionQueryDTOValidator ran before the action.
        /// Business Logic: Three result sets in one round trip; a presence outside the scope gives no house and no parish.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PortalHouseOptionsResult.
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The three lists.</returns>
        public async Task<PortalHouseOptionsResult> GetHouseOptionsAsync(PortalHouseOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            parameters.Add(Params.PortalHouse.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalManage, parameters, async grid => new PortalHouseOptionsResult
            {
                HouseTypes = [.. await grid.ReadAsync<PortalLookupOptionResult>()],
                Houses = [.. await grid.ReadAsync<PortalHouseOptionResult>()],
                Parishes = [.. await grid.ReadAsync<PortalParishOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods
    }
}
