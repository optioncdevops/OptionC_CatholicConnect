namespace CatholicConnect.Congregation.Infrastructure.Repositories.Presence
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPresenceRepository for the Congregation microservice.
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_Portal_Manage through IDapperHandler with the scope of the token (UserContextData: congregation, province, house); only Result DTOs leave this layer.
    /// </summary>
    public class PresenceRepository(IDapperHandler dapperHandler, UserContextData userContext): IPresenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the presences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page of the portal and the diocese drop-down of every module.
        /// Request Flow: PresenceService.GetPresenceListAsync() -> PresenceRepository.GetPresenceListAsync() -> SQL Server.
        /// Validation Details: None; PresenceQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; the scope is the token's.
        /// Repository Interaction: Runs StoredProcedure.PortalManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PresenceListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PresenceListResult>> GetPresenceListAsync(PresenceQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PortalManage, parameters, async grid => new PagedResult<PresenceListResult>
            {
                Items = [.. await grid.ReadAsync<PresenceListResult>()],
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
        /// Request Flow: PresenceService.GetPresenceByIdAsync() -> PresenceRepository.GetPresenceByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A presence of another congregation, province or (Local Superior) another house's presence is not found.
        /// Repository Interaction: Runs StoredProcedure.PortalManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The presence, or null.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null when it is not in scope.</returns>
        public async Task<PresenceResult?> GetPresenceByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var presence = await dapperHandler.QueryFirstOrDefaultAsync<PresenceResult>(StoredProcedure.PortalManage, parameters, CommandType.StoredProcedure);
            return presence;
        }

        #endregion GET Methods
    }
}
