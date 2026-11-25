namespace CatholicConnect.Event.Infrastructure.Repositories.RoleRight
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRoleRightRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_RoleRight_Manage through IDapperHandler; the organisation comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class RoleRightRepository(IDapperHandler dapperHandler, UserContextData userContext): IRoleRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles whose page rights can be edited.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role picker of the Role Rights page.
        /// Request Flow: IRoleRightService.GetRoleRightRolesAsync() -> RoleRightRepository.GetRoleRightRolesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The roles, possibly none.
        /// </remarks>
        /// <returns>The roles.</returns>
        public async Task<List<RoleRightRoleResult>> GetRoleRightRolesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<RoleRightRoleResult>(StoredProcedure.RoleRightManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads every page of the portal with the effective access of one role in the signed-in organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Rights page.
        /// Request Flow: IRoleRightService.GetRoleRightsAsync() -> RoleRightRepository.GetRoleRightsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The organisation is UserContextData.ParishId; the organisation row wins over the default row.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: One row per page; empty for a role that cannot be edited.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>The pages with their access.</returns>
        public async Task<List<RoleRightResult>> GetRoleRightsAsync(RoleRightQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, query.RoleId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<RoleRightResult>(StoredProcedure.RoleRightManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the page rights of one role for the signed-in organisation in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Role Rights page.
        /// Request Flow: IRoleRightService.UpdateRoleRightsAsync() -> RoleRightRepository.UpdateRoleRightsAsync() -> SQL Server.
        /// Validation Details: None; the validator has run.
        /// Business Logic: The rights are serialised to JSON (CommonMethods.SerializeObject); the organisation is UserContextData.ParishId.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The role and its page rights.</param>
        /// <returns>The outcome.</returns>
        public async Task<EventSaveResult> UpdateRoleRightsAsync(RoleRightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.RoleRight.Rights, CommonMethods.SerializeObject(input.Rights), DbType.String, size: -1);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<EventSaveResult>(StoredProcedure.RoleRightManage, parameters, CommandType.StoredProcedure);
            return row ?? new EventSaveResult();
        }

        #endregion PUT Methods
    }
}
