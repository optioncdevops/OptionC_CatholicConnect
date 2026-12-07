namespace CatholicConnect.Parish.Infrastructure.Repositories.PersonSearch
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPersonSearchRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Person_Search through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class PersonSearchRepository(IDapperHandler dapperHandler, UserContextData userContext): IPersonSearchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the people of one kind the signed-in user's parish may choose.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the ministry member dialogs (server-side search).
        /// Request Flow: IMinistryService.SearchPeopleAsync() -> IPersonSearchRepository.SearchPeopleAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Members and religious people of the parish, pastors of the parish's diocese; prefix search on the last or first name; sorted by name.
        /// Repository Interaction: Runs StoredProcedure.PersonSearch through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PersonSearchResult.
        /// </remarks>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PersonType, query.PersonType, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PersonSearch, parameters, async grid => new PagedResult<PersonSearchResult>
            {
                Items = [.. await grid.ReadAsync<PersonSearchResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
