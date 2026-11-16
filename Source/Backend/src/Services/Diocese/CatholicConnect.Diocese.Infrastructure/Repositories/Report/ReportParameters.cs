namespace CatholicConnect.Diocese.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Builds the SQL parameters every paged report call of Diocese.usp_Report_Manage shares (the action, the diocese and the paging), so the eight list methods do not repeat them (a service
    /// project has no private methods).
    /// </summary>
    public static class ReportParameters
    {
        /// <summary>
        /// Builds the parameters of a paged report list: the action, the diocese of the signed-in user, and the page, the search, the sort column and the sort direction.
        /// </summary>
        /// <param name="query">The paging, search and sort of the request.</param>
        /// <param name="actionId">The DefaultNumber member of the report action.</param>
        /// <param name="user">The signed-in user: the diocese.</param>
        /// <returns>The parameters, without the filters of the report.</returns>
        public static DynamicParameters ForPage(PagedQueryDTO query, int actionId, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(user);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, user.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }
    }
}
