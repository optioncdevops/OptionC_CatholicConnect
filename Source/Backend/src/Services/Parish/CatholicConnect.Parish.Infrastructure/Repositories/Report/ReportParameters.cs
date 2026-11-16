namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// The parameters every report procedure shares (the paging, the search, the sort and the date range), so the report repositories of phase 13 add them the
    /// same way.
    /// </summary>
    public static class ReportParameters
    {
        /// <summary>
        /// Adds the paging, search and sort parameters of a report page.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Adds the date range of a report (dates without a time).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query holding the range.</param>
        public static void AddRange(DynamicParameters parameters, ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Report.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Report.ToDate, query.ToDate, DbType.Date);
        }
    }
}
