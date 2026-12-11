namespace CatholicConnect.Parish.Infrastructure.Repositories.CommunityDirectory
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICommunityDirectoryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CommunityDirectory_Get (actions 1 to 4) through IDapperHandler; read only, for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CommunityDirectoryRepository(IDapperHandler dapperHandler, UserContextData userContext): ICommunityDirectoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetSummaryAsync() -> ICommunityDirectoryRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Live rows only; the parish is UserContextData.ParishId (the token's).
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts, or null when the procedure returns no row.
        /// </remarks>
        ///         /// <returns>The counts.</returns>
        public async Task<CommunityDirectorySummaryResult?> GetSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var summary = await dapperHandler.QueryFirstOrDefaultAsync<CommunityDirectorySummaryResult>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetFamilyListAsync() -> ICommunityDirectoryRepository.GetFamilyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Two (families) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryFamilyResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryFamilyResult>> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.Letter, query.Letter, DbType.String);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryFamilyResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryFamilyResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the staff of the signed-in user's parish who are not archived.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetStaffListAsync() -> ICommunityDirectoryRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Three (staff) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryStaffResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryStaffResult>> GetStaffListAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryStaffResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryStaffResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the associations, councils or communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations, Councils and Communities lists of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetMinistryListAsync() -> ICommunityDirectoryRepository.GetMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, the kind, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Four (ministries) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryMinistryResult.
        /// </remarks>
        /// <param name="query">The ministry kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryMinistryResult>> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.Kind, (byte)query.Kind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryMinistryResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryMinistryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the Parish tab: the parish, its clergy and its recurring Mass times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish tab of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetParishAsync() -> ICommunityDirectoryRepository.GetParishAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish (null when not found), the clergy and the Mass times.
        /// </remarks>
        /// <returns>The Parish tab.</returns>
        public async Task<CommunityDirectoryParishResult> GetParishAsync()
        {
            var parameters = Scope(DefaultNumber.Five);
            var parish = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new CommunityDirectoryParishResult
            {
                Parish = await grid.ReadFirstOrDefaultAsync<CommunityDirectoryParishInfoResult>(),
                Clergy = [.. await grid.ReadAsync<CommunityDirectoryPersonResult>()],
                MassTimes = [.. await grid.ReadAsync<CommunityDirectoryMassTimeResult>()]
            }, CommandType.StoredProcedure);
            return parish;
        }

        /// <summary>
        /// Reads the active councils of the parish with their active members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetCouncilsAsync() -> ICommunityDirectoryRepository.GetCouncilsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; the councils, then their members, put under their council.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The councils in name order, each with its members in role order.
        /// </remarks>
        /// <returns>The councils.</returns>
        public async Task<List<CommunityDirectoryCouncilResult>> GetCouncilsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var councils = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid =>
            {
                List<CommunityDirectoryCouncilResult> rows = [.. await grid.ReadAsync<CommunityDirectoryCouncilResult>()];
                var members = (await grid.ReadAsync<CommunityDirectoryCouncilMemberResult>()).ToLookup(member => member.CouncilId);
                rows.ForEach(council => council.Members = [.. members[council.Id]]);
                return rows;
            }, CommandType.StoredProcedure);
            return councils;
        }

        /// <summary>
        /// Reads the next and the last council meetings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Meetings card of the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetMeetingsAsync() -> ICommunityDirectoryRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; at most six upcoming and six past meetings.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The upcoming meetings first, then the past ones.
        /// </remarks>
        /// <returns>The meetings.</returns>
        public async Task<List<CommunityDirectoryMeetingResult>> GetMeetingsAsync()
        {
            var parameters = Scope(DefaultNumber.Seven);
            var meetings = await dapperHandler.QueryAsync<CommunityDirectoryMeetingResult>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return [.. meetings];
        }

        /// <summary>
        /// Reads the active schools of the parish with their active staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the School tab.
        /// Request Flow: ICommunityDirectoryService.GetSchoolsAsync() -> ICommunityDirectoryRepository.GetSchoolsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; elementary and high schools located in, sponsored by or linked to the parish, then their staff, put under their school.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The schools in name order, each with its staff.
        /// </remarks>
        /// <returns>The schools.</returns>
        public async Task<List<CommunityDirectorySchoolResult>> GetSchoolsAsync()
        {
            var parameters = Scope(DefaultNumber.Eight);
            var schools = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid =>
            {
                List<CommunityDirectorySchoolResult> rows = [.. await grid.ReadAsync<CommunityDirectorySchoolResult>()];
                var staff = (await grid.ReadAsync<CommunityDirectorySchoolStaffResult>()).ToLookup(person => person.InstitutionId);
                rows.ForEach(school => school.Staff = [.. staff[school.Id]]);
                return rows;
            }, CommandType.StoredProcedure);
            return schools;
        }

        /// <summary>
        /// Searches the families, staff, associations, councils and communities of the parish by name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the results of the search box of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.SearchAsync() -> ICommunityDirectoryRepository.SearchAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; a blank search finds nothing; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectorySearchResult.
        /// </remarks>
        /// <param name="query">The search text and the paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectorySearchResult>> SearchAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectorySearchResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectorySearchResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the first letters of the family names of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable the A to Z buttons of the Members tab that have families.
        /// Request Flow: ICommunityDirectoryService.GetLettersAsync() -> ICommunityDirectoryRepository.GetLettersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; upper-case letters A to Z in order.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Ten through IDapperHandler.QueryAsync.
        /// Response Details: The letters.
        /// </remarks>
        /// <returns>The letters.</returns>
        public async Task<List<string>> GetLettersAsync()
        {
            var parameters = Scope(DefaultNumber.Ten);
            var letters = await dapperHandler.QueryAsync<string>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return [.. letters];
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
