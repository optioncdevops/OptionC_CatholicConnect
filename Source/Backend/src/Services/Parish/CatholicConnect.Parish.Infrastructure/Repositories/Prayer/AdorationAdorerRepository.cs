namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAdorationAdorerRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.AdorationAdorerList through IDapperHandler with the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class AdorationAdorerRepository(IDapperHandler dapperHandler, UserContextData userContext): IAdorationAdorerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the adorers of an adoration hour of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of the adorers on the Prayer Content tab.
        /// Request Flow: IAdorationAdorerService.GetAdorationAdorersAsync() -> IAdorationAdorerRepository.GetAdorationAdorersAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure returns people only of a row of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.AdorationAdorerList through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ContentPersonResult.
        /// </remarks>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ContentPersonResult>> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.AdorationAdorerList, parameters, async grid => new PagedResult<ContentPersonResult>
            {
                Items = [.. await grid.ReadAsync<ContentPersonResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
