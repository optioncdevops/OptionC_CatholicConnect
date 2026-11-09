namespace CatholicConnect.Diocese.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls the sign-in, access and password procedures through IDapperHandler; the diocese, user and role of a check come from UserContextData.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail address, with its held roles and its menu.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Reads the three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account (null when not found), its roles and its menu.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The account, roles and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByEmailAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            var account = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Roles = [.. await grid.ReadAsync<RoleResult>()],
                Menu = [.. await grid.ReadAsync<MenuFeatureResult>()]
            }, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads an account by its identifier, with its held roles and the menu of the given role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load the session of the signed-in user.
        /// Request Flow: IAuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Reads the three result sets in one round trip; the procedure uses the role only when the account holds it.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId and @RoleId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account (null when not found), its roles and the menu of the active role.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="roleId">The role to load the menu for.</param>
        /// <returns>The account, roles and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userId, DbType.Int32);
            parameters.Add(Params.Authentication.RoleId, roleId, DbType.Int32);
            var account = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Roles = [.. await grid.ReadAsync<RoleResult>()],
                Menu = [.. await grid.ReadAsync<MenuFeatureResult>()]
            }, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads the access of the signed-in user to one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check run before every Diocese API action.
        /// Request Flow: IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese, user and role of UserContextData; the procedure re-reads the account.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Diocese.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new password hash for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change after the service checked the current password.
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account and the UpdatedBy stamp are the signed-in user (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="passwordHash">The new hash (HashEncryption.HashPassword output).</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> ChangePasswordAsync(string passwordHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.PasswordHash, passwordHash, DbType.AnsiString, size: AuthenticationLimits.PasswordHashMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationChangePassword, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
