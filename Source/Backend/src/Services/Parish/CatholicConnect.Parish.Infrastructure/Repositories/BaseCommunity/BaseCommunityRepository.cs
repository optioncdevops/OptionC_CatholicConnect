namespace CatholicConnect.Parish.Infrastructure.Repositories.BaseCommunity
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBaseCommunityRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_BaseCommunity_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class BaseCommunityRepository(IDapperHandler dapperHandler, UserContextData userContext): IBaseCommunityRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the base communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Base Community grid.
        /// Request Flow: IBaseCommunityService.GetBaseCommunitiesAsync() -> IBaseCommunityRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of BaseCommunityListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<BaseCommunityListResult>> GetListAsync(BaseCommunityQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaseCommunityManage, parameters, async grid => new PagedResult<BaseCommunityListResult>
            {
                Items = [.. await grid.ReadAsync<BaseCommunityListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IBaseCommunityService.GetBaseCommunityAsync() -> IBaseCommunityRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A community of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The community with the president's name and the counts, or null.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The community, or null.</returns>
        public async Task<BaseCommunityResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var community = await dapperHandler.QueryFirstOrDefaultAsync<BaseCommunityResult>(StoredProcedure.BaseCommunityManage, parameters, CommandType.StoredProcedure);
            return community;
        }

        /// <summary>
        /// Reads one page of the live families of a base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families card of the edit form (server-side paging, search and sort).
        /// Request Flow: IBaseCommunityService.GetFamiliesAsync() -> IBaseCommunityRepository.GetFamiliesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A community of another parish has no rows; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Six (families) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of BaseCommunityFamilyResult.
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<BaseCommunityFamilyResult>> GetFamiliesAsync(BaseCommunityFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, query.BaseCommunityId, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaseCommunityManage, parameters, async grid => new PagedResult<BaseCommunityFamilyResult>
            {
                Items = [.. await grid.ReadAsync<BaseCommunityFamilyResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the members of a base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members card of the edit form (server-side paging, search and sort).
        /// Request Flow: IBaseCommunityService.GetMembersAsync() -> IBaseCommunityRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live, not archived members of the live families; a community of another parish has no rows.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Seven (members) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of BaseCommunityMemberResult.
        /// </remarks>
        /// <param name="query">The community, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<BaseCommunityMemberResult>> GetMembersAsync(BaseCommunityMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Id, query.BaseCommunityId, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaseCommunityManage, parameters, async grid => new PagedResult<BaseCommunityMemberResult>
            {
                Items = [.. await grid.ReadAsync<BaseCommunityMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the heads of the live families of a base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the President select of the edit form.
        /// Request Flow: IBaseCommunityService.GetPresidentsAsync() -> IBaseCommunityRepository.GetPresidentsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live, not archived heads; the family name is the detail.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Eight (presidents) through IDapperHandler.QueryAsync.
        /// Response Details: The heads by name.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The heads with their family names.</returns>
        public async Task<List<PersonSearchResult>> GetPresidentsAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var heads = await dapperHandler.QueryAsync<PersonSearchResult>(StoredProcedure.BaseCommunityManage, parameters, CommandType.StoredProcedure);
            return [.. heads];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a base community to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IBaseCommunityService.AddBaseCommunityAsync() -> IBaseCommunityRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; a new community has no president.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a BaseCommunitySaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<BaseCommunitySaveResult> AddAsync(BaseCommunityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddCommunityParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<BaseCommunitySaveResult>(StoredProcedure.BaseCommunityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IBaseCommunityService.UpdateBaseCommunityAsync() -> IBaseCommunityRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the name and the president.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a BaseCommunitySaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier and the president.</param>
        /// <returns>The outcome.</returns>
        public async Task<BaseCommunitySaveResult> UpdateAsync(BaseCommunityUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddCommunityParameters(parameters, input);
            parameters.Add(Params.BaseCommunity.PresidentMemberId, input.PresidentMemberId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<BaseCommunitySaveResult>(StoredProcedure.BaseCommunityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a base community of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IBaseCommunityService.DeleteBaseCommunityAsync() -> IBaseCommunityRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while live families belong to it.
        /// Repository Interaction: Runs StoredProcedure.BaseCommunityManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a BaseCommunitySaveStatus.
        /// </remarks>
        /// <param name="id">The community identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<BaseCommunitySaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<BaseCommunitySaveResult>(StoredProcedure.BaseCommunityManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the paging, search and sort values of a list.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The paging, search and sort values.</param>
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
        /// Adds the columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddCommunityParameters(DynamicParameters parameters, BaseCommunityDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: BaseCommunityLimits.NameMaxLength);
            parameters.Add(Params.BaseCommunity.AreaCovered, input.AreaCovered, DbType.String, size: BaseCommunityLimits.AreaMaxLength);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.BaseCommunity.Description, input.Description, DbType.String, size: BaseCommunityLimits.DescriptionMaxLength);
        }

        #endregion Helpers
    }
}
