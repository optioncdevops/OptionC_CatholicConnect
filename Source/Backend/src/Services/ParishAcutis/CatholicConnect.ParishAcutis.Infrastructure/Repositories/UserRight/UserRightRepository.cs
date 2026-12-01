namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.UserRight
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IUserRightRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_UserRight_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs
    ///   leave this layer.
    /// </summary>
    public class UserRightRepository(IDapperHandler dapperHandler, UserContextData userContext): IUserRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles of a portal that the User Rights screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The Acutis portal lists the Acutis roles; the Diocese and Parish portals are common places and list the system roles only (the roles a diocese or parish added itself are not offered).
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.One (roles of a portal) through IDapperHandler.QueryAsync.
        /// Response Details: The roles by name.
        /// </remarks>
        /// <param name="query">The portal.</param>
        /// <returns>The roles.</returns>
        public async Task<List<UserRightOptionResult>> GetRightRoleListAsync(UserRightPortalDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, query.PortalId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, query.PortalId != (int)UserRightPortal.Acutis, DbType.Boolean);
            var roles = await dapperHandler.QueryAsync<UserRightOptionResult>(StoredProcedure.UserRightManage, parameters, CommandType.StoredProcedure);
            return [.. roles];
        }

        /// <summary>
        /// Reads the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None; the scope DTO was validated before the action ran.
        /// Business Logic: A feature with no stored right has the access 0 (Deny); for the Diocese and Parish portals the access of a feature is the value every diocese or parish shares, or none when they differ; the outcome says whether the role is valid for the portal.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Two (get the rights) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome, the names and the features.
        /// </remarks>
        /// <param name="query">The portal and the role.</param>
        /// <returns>The header and the features.</returns>
        public async Task<UserRightsReadResult> GetRightsAsync(UserRightScopeDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, query.PortalId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, query.PortalId != (int)UserRightPortal.Acutis, DbType.Boolean);
            parameters.Add(Params.Common.RoleId, query.RoleId, DbType.Int32);
            var rights = await dapperHandler.QueryMultipleAsync(StoredProcedure.UserRightManage, parameters, async grid =>
            {
                var header = await grid.ReadSingleAsync<UserRightHeaderResult>();
                return new UserRightsReadResult { Result = header.Result, RoleName = header.RoleName, Features = [.. await grid.ReadAsync<UserRightFeatureResult>()] };
            }, CommandType.StoredProcedure);
            return rights;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy and UpdatedBy; the procedure checks the role, the features, the access rights and the lock-out rules and
        /// writes the rights in one transaction (for the Diocese and Parish portals: the system defaults and every live diocese or parish at once).
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Three (save) and the rights as the table type StoredProcedure.UserRightType
        /// through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserRightStatus and the number of rights changed.
        /// </remarks>
        /// <param name="input">The portal, the role and the rights.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<UserRightSaveResult> SaveRightsAsync(UserRightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rights = new DataTable();
            rights.Columns.Add(nameof(UserRightItemDTO.FeatureId), typeof(int));
            rights.Columns.Add(nameof(UserRightItemDTO.AccessRight), typeof(byte));
            foreach (var item in input.Rights)
            {
                rights.Rows.Add(item.FeatureId, (byte)item.AccessRight);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, input.PortalId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, input.PortalId != (int)UserRightPortal.Acutis, DbType.Boolean);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.UserRight.Rights, rights.AsTableValuedParameter(StoredProcedure.UserRightType));
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<UserRightSaveResult>(StoredProcedure.UserRightManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
