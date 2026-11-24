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
        /// Reads an account by its e-mail address, with its held roles and its menu, and checks the typed password in the database.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Reads the three result sets in one round trip; the procedure sets PasswordMatches from the encrypted password.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email and @Password through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account (null when not found), its roles and its menu.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, roles and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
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
            parameters.Add(Params.Common.RoleId, roleId, DbType.Int32);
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
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Finds the account a CFR launch signs in: the live account with the e-mail CFR proved in the diocese CFR named.
        /// </summary>
        /// <remarks>
        /// Purpose: Match a CFR person to a Diocese portal account without a password.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> IAuthenticationRepository.FindLaunchUserIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure matches the e-mail, the diocese id and the portal-access flag; a deleted account or diocese is not found. Identity is by ids, never by name.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationFindLaunchUser through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The account id, or 0 when none matches.
        /// </remarks>
        /// <param name="email">The e-mail address CFR proved.</param>
        /// <param name="entityId">The Diocese id (dbo.Diocese.Id) CFR sent as this product's id of the diocese.</param>
        /// <returns>The account id, or 0.</returns>
        public async Task<int> FindLaunchUserIdAsync(string email, int entityId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.DioceseId, entityId, DbType.Int32);
            int userId = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationFindLaunchUser, parameters, CommandType.StoredProcedure);
            return userId;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the password of the signed-in user when the current password is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change; the procedure checks the current password and encrypts the new one (dbo.usp_Password_Encrypt).
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account and the UpdatedBy stamp are the signed-in user (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed (0 when the current password is wrong).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Authentication.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationChangePassword, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Consumes a sign-in-as transfer: marks it used and returns the account it signs in.
        /// </summary>
        /// <remarks>
        /// Purpose: The auto-login page opened by an Acutis administrator.
        /// Request Flow: IAuthenticationService.ConsumeLoginTransferAsync() -> IAuthenticationRepository.ConsumeLoginTransferAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure consumes the transfer in one UPDATE, so it works once; a transfer made for another portal is not consumed.
        /// Repository Interaction: Runs StoredProcedure.LoginTransferManage (dbo.usp_LoginTransfer_Manage, ActionId Three) with @TransferId and the Diocese portal.
        /// Response Details: The id of the account to sign in, or 0 when the transfer is unknown, used, expired or for another portal.
        /// </remarks>
        /// <param name="transferId">The id of the transfer.</param>
        /// <returns>The id of the account, or 0.</returns>
        public async Task<int> ConsumeLoginTransferAsync(Guid transferId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Authentication.TransferId, transferId, DbType.Guid);
            parameters.Add(Params.Authentication.TargetPortal, (byte)LoginTransferPortal.Diocese, DbType.Byte);
            int userId = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.LoginTransferManage, parameters, CommandType.StoredProcedure);
            return userId;
        }

        #endregion POST Methods
    }
}
