namespace CatholicConnect.Donor.Infrastructure.Repositories
{
    /// <summary>
    /// The paging, search and sort parameters every list procedure of the Donor service takes. Shared by the list methods of the repositories
    /// (it lived in the Organization repository until the organisation screens moved to the Acutis portal, script 070).
    /// </summary>
    public static class RepositoryPaging
    {
        /// <summary>
        /// Adds the paging, search and sort parameters of a list query, as given (the validator owns the ranges).
        /// </summary>
        /// <param name="parameters">The parameters to add to.</param>
        /// <param name="query">The validated list query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }
    }
}
