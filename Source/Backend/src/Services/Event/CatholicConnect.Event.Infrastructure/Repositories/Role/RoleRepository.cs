namespace CatholicConnect.Event.Infrastructure.Repositories.Role
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRoleRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Role_Manage through IDapperHandler; the organisation (the tenant slot ParishId) and the caller come from UserContextData, never from the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class RoleRepository(IDapperHandler dapperHandler, UserContextData userContext): IRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the roles of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Roles list.
        /// Request Flow: IRoleService.GetRoleListAsync() -> RoleRepository.GetRoleListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationRoleResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<OrganizationRoleResult>> GetRoleListAsync(RoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.RoleManage, parameters, async grid => new PagedResult<OrganizationRoleResult>
            {
                Items = [.. await grid.ReadAsync<OrganizationRoleResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IRoleService.GetRoleByIdAsync() -> RoleRepository.GetRoleByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A role that is not one of the organisation gives no row.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The role, or null.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role, or null.</returns>
        public async Task<OrganizationRoleResult?> GetRoleByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<OrganizationRoleResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads every role of the organisation for a pick list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role field of the user form.
        /// Request Flow: IRoleService.GetRoleOptionsAsync() -> RoleRepository.GetRoleOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The built-in role and the roles the organisation added, by name; a few dozen rows at most.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The roles.
        /// </remarks>
        /// <returns>The roles.</returns>
        public async Task<List<RoleOptionResult>> GetRoleOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<RoleOptionResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form.
        /// Request Flow: IRoleService.AddRoleAsync() -> RoleRepository.AddRoleAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a name a live role of the organisation already has.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddRoleAsync(RoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Role.RoleName, input.RoleName, DbType.String, size: RoleLimits.NameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IRoleService.UpdateRoleAsync() -> RoleRepository.UpdateRoleAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure changes a role of the organisation only, never the built-in role.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The new name.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateRoleAsync(int id, RoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Role.RoleName, input.RoleName, DbType.String, size: RoleLimits.NameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a role.
        /// Request Flow: IRoleService.DeleteRoleAsync() -> RoleRepository.DeleteRoleAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets IsDeleted and removes the page rights of the role; it refuses the built-in role and a role staff still hold.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteRoleAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
