namespace CatholicConnect.Parish.Infrastructure.Repositories.SacramentMember
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentMemberRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Person_Search (type 10) and Parish.usp_SacramentMember_Get through IDapperHandler for the parish of UserContextData.
    /// </summary>
    public class SacramentMemberRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live members of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The member picker of the register forms (server-side search).
        /// Request Flow: ISacramentMemberService.SearchMembersAsync() -> ISacramentMemberRepository.SearchMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live, not archived members of the parish; prefix search on the last or first name; sorted by name.
        /// Repository Interaction: Runs StoredProcedure.PersonSearch with the member type through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PersonSearchResult (the detail is the member code).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PersonSearchResult>> SearchMembersAsync(SacramentMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.InstitutionMember.PersonType, InstitutionPersonType.Member, DbType.Int32);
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

        /// <summary>
        /// Reads one live member of the signed-in user's parish with the baptism data.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill a register form from the chosen member.
        /// Request Flow: ISacramentMemberService.GetMemberAsync() -> ISacramentMemberRepository.GetMemberAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.SacramentMemberGet through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The member, or null.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The member or null.</returns>
        public async Task<SacramentMemberResult?> GetMemberAsync(int memberId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, memberId, DbType.Int32);
            var member = await dapperHandler.QueryFirstOrDefaultAsync<SacramentMemberResult>(StoredProcedure.SacramentMemberGet, parameters, CommandType.StoredProcedure);
            return member;
        }

        #endregion GET Methods
    }
}
