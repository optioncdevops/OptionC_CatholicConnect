namespace CatholicConnect.Event.Infrastructure.Repositories.ParticipantDirectory
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParticipantDirectoryRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_ParticipantDirectory_Manage through IDapperHandler; the organization (the tenant slot ParishId) comes from UserContextData, never from the request; only Result
    ///   DTOs leave this layer and no password is ever returned.
    /// </summary>
    public class ParticipantDirectoryRepository(IDapperHandler dapperHandler, UserContextData userContext): IParticipantDirectoryRepository
    {
        /// <summary>
        /// Reads one page of the participants who booked an event of the organization.
        /// </summary>
        /// <remarks>
        /// Purpose: The Participants list.
        /// Request Flow: IParticipantDirectoryService.GetParticipantListAsync() -> ParticipantDirectoryRepository.GetParticipantListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParticipantDirectoryManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParticipantDirectoryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParticipantDirectoryResult>> GetParticipantListAsync(ParticipantDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParticipantDirectoryManage, parameters, async grid => new PagedResult<ParticipantDirectoryResult>
            {
                Items = [.. await grid.ReadAsync<ParticipantDirectoryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }
    }
}
