namespace CatholicConnect.Diocese.Infrastructure.Repositories.MinistryGroup
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_MinistryGroup_Manage reads that return a page, so the five calls share one list (a service project has no private methods).
    /// </summary>
    public static class MinistryGroupParameters
    {
        /// <summary>
        /// Builds the parameters of one page of the Groups pages: the action, the diocese, the caller (the signed-in user), the group and the paging, search and sort values.
        /// </summary>
        /// <param name="actionId">The action of the procedure.</param>
        /// <param name="user">The signed-in user (diocese and person).</param>
        /// <param name="ministryId">The group, or null for "my groups".</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The parameters.</returns>
        public static DynamicParameters ForPage(int actionId, UserContextData user, int? ministryId, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(user);
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, user.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, user.UserId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, ministryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }
    }

    /// <summary>
    /// Dapper (SQL Server) implementation of IMinistryGroupRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_MinistryGroup_Manage through IDapperHandler; the diocese and the person come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MinistryGroupRepository(IDapperHandler dapperHandler, UserContextData userContext): IMinistryGroupRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the ministries the signed-in user is an active member of.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: IMinistryGroupService.GetMyGroupsAsync() -> IMinistryGroupRepository.GetMyGroupsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CallerId, so only the caller's own memberships are read.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.One (my groups) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryGroupSummaryResult>> GetMyGroupsAsync(MinistryGroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = MinistryGroupParameters.ForPage((int)DefaultNumber.One, userContext, null, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryGroupManage, parameters, async grid => new PagedResult<MinistryGroupSummaryResult>
            {
                Items = [.. await grid.ReadAsync<MinistryGroupSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the header of one group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the group details page.
        /// Request Flow: IMinistryGroupService.GetGroupAsync() -> IMinistryGroupRepository.GetGroupAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A group the caller is not an active member of answers as if it did not exist.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Two (header) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The header, or null.
        /// </remarks>
        /// <param name="ministryId">The group (ministry) identifier.</param>
        /// <returns>The header or null.</returns>
        public async Task<MinistryGroupResult?> GetGroupAsync(int ministryId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.MinistryId, ministryId, DbType.Int32);
            var group = await dapperHandler.QueryFirstOrDefaultAsync<MinistryGroupResult>(StoredProcedure.MinistryGroupManage, parameters, CommandType.StoredProcedure);
            return group;
        }

        /// <summary>
        /// Reads one page of the members of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Group Members grid.
        /// Request Flow: IMinistryGroupService.GetMembersAsync() -> IMinistryGroupRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Three (members) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupMemberResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryGroupMemberResult>> GetMembersAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = MinistryGroupParameters.ForPage((int)DefaultNumber.Three, userContext, query.MinistryId, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryGroupManage, parameters, async grid => new PagedResult<MinistryGroupMemberResult>
            {
                Items = [.. await grid.ReadAsync<MinistryGroupMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the activities of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Group Activities grid.
        /// Request Flow: IMinistryGroupService.GetActivitiesAsync() -> IMinistryGroupRepository.GetActivitiesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Four (activities) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ActivitySummaryResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ActivitySummaryResult>> GetActivitiesAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = MinistryGroupParameters.ForPage((int)DefaultNumber.Four, userContext, query.MinistryId, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryGroupManage, parameters, async grid => new PagedResult<ActivitySummaryResult>
            {
                Items = [.. await grid.ReadAsync<ActivitySummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the meetings of a group the signed-in user belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Minutes of Meeting grid.
        /// Request Flow: IMinistryGroupService.GetMeetingsAsync() -> IMinistryGroupRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Empty when the caller is not an active member of the group.
        /// Repository Interaction: Runs StoredProcedure.MinistryGroupManage with ActionId DefaultNumber.Five (minutes) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryGroupMeetingResult.
        /// </remarks>
        /// <param name="query">The group and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryGroupMeetingResult>> GetMeetingsAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = MinistryGroupParameters.ForPage((int)DefaultNumber.Five, userContext, query.MinistryId, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryGroupManage, parameters, async grid => new PagedResult<MinistryGroupMeetingResult>
            {
                Items = [.. await grid.ReadAsync<MinistryGroupMeetingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
