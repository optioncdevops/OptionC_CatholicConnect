namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Role
{
    /// <summary>
    /// Dapper implementation of IRoleRepository: every call is ParishAcutis.usp_Role_Manage with an ActionId from DefaultNumber. The creator and updater are the signed-in user.
    /// </summary>
    public class RoleRepository(IDapperHandler dapperHandler, UserContextData userContext): IRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles and the total count by ParishAcutis.usp_Role_Manage ActionId 5 (page and count in one call).
        /// </summary>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<RoleItemResult>> GetRoleListAsync(RoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.RoleManage, parameters, async grid => new PagedResult<RoleItemResult>
            {
                Items = [.. await grid.ReadAsync<RoleItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one role by ParishAcutis.usp_Role_Manage ActionId 4.
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>The role, or null when it does not exist or is deleted.</returns>
        public async Task<RoleItemResult?> GetRoleByIdAsync(RoleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<RoleItemResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role by ParishAcutis.usp_Role_Manage ActionId 1 (CreatedBy is the signed-in user).
        /// </summary>
        /// <param name="input">The role name.</param>
        /// <returns>The outcome: the new id, or -1 when the name exists.</returns>
        public async Task<RoleSaveResult> AddRoleAsync(RoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: RoleLimits.NameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RoleSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role by ParishAcutis.usp_Role_Manage ActionId 2 (UpdatedBy is the signed-in user).
        /// </summary>
        /// <param name="input">The identifier and the new name.</param>
        /// <returns>The outcome as a RoleSaveStatus.</returns>
        public async Task<RoleSaveResult> UpdateRoleAsync(RoleUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: RoleLimits.NameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RoleSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role by ParishAcutis.usp_Role_Manage ActionId 3 (UpdatedBy is the signed-in user).
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>The outcome as a RoleSaveStatus.</returns>
        public async Task<RoleSaveResult> DeleteRoleAsync(RoleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, key.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RoleSaveResult>(StoredProcedure.RoleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
