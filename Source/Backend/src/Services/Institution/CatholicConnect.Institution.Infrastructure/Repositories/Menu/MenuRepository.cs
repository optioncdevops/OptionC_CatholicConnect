namespace CatholicConnect.Institution.Infrastructure.Repositories.Menu
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMenuRepository for the Institution microservice (Institutions phase IN2).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_ModuleRight_Manage through IDapperHandler with the account's row the service has just re-read; only Result DTOs leave this layer.
    /// </summary>
    public class MenuRepository(IDapperHandler dapperHandler): IMenuRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the effective right of the account's row on one menu feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter).
        /// Request Flow: AuthenticationService.CheckFeatureAccessAsync() -> MenuRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the values come from the database row the service has just read, never from the request.
        /// Business Logic: Resolved in SQL Server: the institution's or the default right of the role, improved for a Staff account by its Institution.UserModuleAccess row.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only or 0 Deny.
        /// </remarks>
        /// <param name="query">The institution, the account's row, its role and the feature.</param>
        /// <returns>1 Read/Write, 2 Read Only or 0 Deny.</returns>
        public async Task<int> GetAccessRightAsync(MenuQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, query.InstitutionId, DbType.Int32);
            parameters.Add(Params.Menu.InstitutionUserId, query.InstitutionUserId, DbType.Int32);
            parameters.Add(Params.Menu.PortalRole, query.PortalRole, DbType.Byte);
            parameters.Add(Params.Menu.FeatureId, query.FeatureId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the menu of the account's row: the active features with Read/Write or Read Only, in sidebar order.
        /// </summary>
        /// <remarks>
        /// Purpose: The menu answered with the sign-in, the session and Menu/GetMenu.
        /// Request Flow: AuthenticationService / MenuService -> MenuRepository.GetMenuAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 10 rows (Institution.ModuleFeature); no paging.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: The menu entries in sidebar order.
        /// </remarks>
        /// <param name="query">The institution, the account's row and its role.</param>
        /// <returns>The menu entries.</returns>
        public async Task<List<MenuFeatureResult>> GetMenuAsync(MenuQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, query.InstitutionId, DbType.Int32);
            parameters.Add(Params.Menu.InstitutionUserId, query.InstitutionUserId, DbType.Int32);
            parameters.Add(Params.Menu.PortalRole, query.PortalRole, DbType.Byte);
            return [.. await dapperHandler.QueryAsync<MenuFeatureResult>(StoredProcedure.ModuleRightManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods
    }
}
