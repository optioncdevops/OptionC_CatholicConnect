namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationReport
{
    /// <summary>
    /// Builds the SQL parameters every call of dbo.usp_CongregationReport_Get shares (the action, the scope of the token, the presence filter and the paging), so the eight list methods
    /// of CongregationReportRepository do not repeat them (a service project has no private methods).
    /// </summary>
    public static class CongregationReportParameters
    {
        /// <summary>
        /// Builds the parameters of a Diocese report call: the action, the diocese of the signed-in staff user, the type and presence filters, and the page, search and sort.
        /// </summary>
        /// <param name="query">The paging, search, sort and the shared filters of the request.</param>
        /// <param name="actionId">The DefaultNumber member of the report action.</param>
        /// <param name="user">The signed-in user: the diocese.</param>
        /// <returns>The parameters, without the filters of the report.</returns>
        public static DynamicParameters ForDiocese(CongregationReportQueryDTO query, int actionId, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(user);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, user.DioceseId, DbType.Int32);
            parameters.Add(Params.CongregationReport.CongregationType, query.CongregationType, DbType.Byte);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }

        /// <summary>
        /// Builds the parameters of a Congregation portal report call: the action, the congregation, province (NULL = every presence) and house (NULL = a Provincial) of the
        /// signed-in account, the presence filter, and the page, search and sort. The type filter is never passed (the congregation is fixed).
        /// </summary>
        /// <param name="query">The paging, search, sort and the shared filters of the request.</param>
        /// <param name="actionId">The DefaultNumber member of the report action.</param>
        /// <param name="user">The signed-in account: the congregation, province and house.</param>
        /// <returns>The parameters, without the filters of the report.</returns>
        public static DynamicParameters ForPortal(CongregationReportQueryDTO query, int actionId, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(user);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, user.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, user.ProvinceId > 0 ? user.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, user.HouseId > 0 ? user.HouseId : null, DbType.Int32);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }
    }
}
