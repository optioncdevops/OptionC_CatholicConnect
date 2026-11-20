namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationParishView
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationParishViewRepository for the DPCommon library (the read-only congregation view of the Parish portal, RC12).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationParishView_Get through IDapperHandler with the parish and the diocese of UserContextData, never values of the request; only Result
    ///   DTOs leave this layer.
    /// </summary>
    public class CongregationParishViewRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationParishViewRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the congregations related to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations tab of the Religious Congregations page.
        /// Request Flow: ICongregationParishViewService.GetCongregationsAsync() -> ICongregationParishViewRepository.GetCongregationsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Related = an active presence of the diocese with an open parish link, a house or a work located in the parish; the page and the total count come
        /// in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishViewGet with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationParishViewListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationParishViewListResult>> GetCongregationsAsync(CongregationParishViewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Paged(DefaultNumber.One, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationParishViewGet, parameters, async grid => new PagedResult<CongregationParishViewListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationParishViewListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the religious currently serving in the parish, its institutions or the works located in it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Religious Serving Here tab of the Religious Congregations page.
        /// Request Flow: ICongregationParishViewService.GetReligiousServingAsync() -> ICongregationParishViewRepository.GetReligiousServingAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The current assignments of kind 4 to the parish, kind 3 to its institutions and kind 2 to the works located in it.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishViewGet with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationReligiousServingResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationReligiousServingResult>> GetReligiousServingAsync(CongregationParishViewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Paged(DefaultNumber.Two, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationParishViewGet, parameters, async grid => new PagedResult<CongregationReligiousServingResult>
            {
                Items = [.. await grid.ReadAsync<CongregationReligiousServingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one congregation related to the parish with its houses and works there.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of the Congregations tab.
        /// Request Flow: ICongregationParishViewService.GetCongregationAsync() -> ICongregationParishViewRepository.GetCongregationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A presence that is not related to the parish gives no profile row (null); the houses and the works are those located in the parish.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishViewGet with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The view, or null.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The view, or null.</returns>
        public async Task<CongregationParishViewDetailResult?> GetCongregationAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var view = await dapperHandler.QueryMultipleAsync<CongregationParishViewDetailResult?>(StoredProcedure.CongregationParishViewGet, parameters, async grid =>
            {
                var profile = await grid.ReadFirstOrDefaultAsync<CongregationParishViewProfileResult>();
                var houses = await grid.ReadAsync<CongregationParishViewHouseResult>();
                var works = await grid.ReadAsync<CongregationParishViewWorkResult>();
                return profile is null ? null : new CongregationParishViewDetailResult { Profile = profile, Houses = [.. houses], Works = [.. works] };
            }, CommandType.StoredProcedure);
            return view;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese and the parish of the signed-in user.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of a list call with the scope, the type filter and the paging values.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Paged(DefaultNumber action, CongregationParishViewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(action);
            parameters.Add(Params.Common.CongregationType, query.CongregationType, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }

        #endregion Helpers
    }
}
