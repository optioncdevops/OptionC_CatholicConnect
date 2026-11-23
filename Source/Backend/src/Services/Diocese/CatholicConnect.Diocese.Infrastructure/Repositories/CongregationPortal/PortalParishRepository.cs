namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPortalParishRepository for the Diocese microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPortalParish_Manage through IDapperHandler with the scope of the token (UserContextData); the proposal runs the Diocese parish link insert and
    ///   marks the row Pending (RC19); only Result DTOs leave this layer.
    /// </summary>
    public class PortalParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IPortalParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish links in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parishes page of the portal (a Provincial).
        /// Request Flow: PortalParishService.GetParishListAsync() -> PortalParishRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; PortalParishQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; each row carries its approval.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalParishManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalParishResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalParishResult>> GetListAsync(PortalParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.PortalParish.LinkKind, query.LinkKind, DbType.Byte);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.ApprovalStatus, query.ApprovalStatus, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalParishManage, parameters, async grid => new PagedResult<PortalParishResult>
            {
                Items = [.. await grid.ReadAsync<PortalParishResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes a parish link of a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Propose Parish dialog (a Provincial).
        /// Request Flow: PortalParishService.ProposeParishAsync() -> PortalParishRepository.ProposeAsync() -> SQL Server.
        /// Validation Details: None; PortalParishProposeDTOValidator ran before the action.
        /// Business Logic: The Diocese link rules; the new row is Pending until the diocese approves it.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalParishManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier or a CongregationParishOutcome.
        /// </remarks>
        /// <param name="input">The presence, the parish, the kind, the start and a note.</param>
        /// <returns>The new identifier, or a CongregationParishOutcome.</returns>
        public async Task<int> ProposeAsync(PortalParishProposeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.PortalParish.LinkKind, input.LinkKind, DbType.Byte);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Builds the parameters every call of the procedure takes: the action and the token's scope.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
