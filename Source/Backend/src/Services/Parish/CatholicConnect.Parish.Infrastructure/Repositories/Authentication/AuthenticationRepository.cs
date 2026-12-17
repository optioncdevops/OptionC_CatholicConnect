namespace CatholicConnect.Parish.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls the sign-in, access and password procedures through IDapperHandler; the parish, user and role of a check come from UserContextData.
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
            parameters.Add(Params.Authentication.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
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
        /// Business Logic: Reads the three result sets in one round trip; the procedure uses the role only when the account holds it, and the parish only when it is the
        /// own parish or a parish of its cluster the role may work in (otherwise the own parish; 0 is the own parish).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId, @RoleId and @ParishId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account in the parish it works in (null when not found), its roles and the menu of the active role.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="roleId">The role to load the menu for.</param>
        /// <param name="parishId">The parish to work in, or 0 for the account's own parish.</param>
        /// <returns>The account, roles and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId, int parishId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, roleId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, parishId, DbType.Int32);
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
        /// Purpose: The server-side permission check run before every Parish API action.
        /// Request Flow: IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, user and role of UserContextData; the procedure re-reads the account.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Parish.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Finds the account a CFR launch signs in: the live account with the e-mail CFR proved, when it is the only one that may use the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Match a CFR person to a Parish portal account without a password.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> IAuthenticationRepository.FindLaunchUserIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure matches the e-mail and the portal-access flag (a deleted account or its deleted parish is not found) and returns an account only when exactly one matches. The parish is the one of the account.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationFindLaunchUser through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The account id, or 0 when none matches.
        /// </remarks>
        /// <param name="email">The e-mail address CFR proved.</param>
        /// <returns>The account id, or 0.</returns>
        public async Task<int> FindLaunchUserIdAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            int userId = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationFindLaunchUser, parameters, CommandType.StoredProcedure);
            return userId;
        }

        /// <summary>
        /// Asks how long sign-in is locked for an e-mail address, without counting an attempt.
        /// </summary>
        /// <remarks>
        /// Purpose: After a wrong password: the attempt that reached the limit already answers the lock.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetSignInLockSecondsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The address does not have to be an account, so the answer never says whether one exists.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage through IDapperHandler.ExecuteScalarAsync with ActionId Two.
        /// Response Details: The seconds the address stays locked, 0 when it is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds left, or 0.</returns>
        public async Task<int> GetSignInLockSecondsAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            int seconds = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, parameters, CommandType.StoredProcedure);
            return seconds;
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
        /// Repository Interaction: Runs StoredProcedure.LoginTransferManage (dbo.usp_LoginTransfer_Manage, ActionId Three) with @TransferId and the Parish portal.
        /// Response Details: The id of the account to sign in, or 0 when the transfer is unknown, used, expired or for another portal.
        /// </remarks>
        /// <param name="transferId">The id of the transfer.</param>
        /// <returns>The id of the account, or 0.</returns>
        public async Task<int> ConsumeLoginTransferAsync(Guid transferId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Authentication.TransferId, transferId, DbType.Guid);
            parameters.Add(Params.Authentication.TargetPortal, (byte)LoginTransferPortal.Parish, DbType.Byte);
            int userId = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.LoginTransferManage, parameters, CommandType.StoredProcedure);
            return userId;
        }

        /// <summary>
        /// Counts one sign-in attempt of an e-mail address before its password is checked, and refuses it while the address is locked.
        /// </summary>
        /// <remarks>
        /// Purpose: Slow down password guessing. The count comes first, so sign-ins sent at the same moment cannot have more passwords checked than the limit allows.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.BeginSignInAttemptAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The attempt that reaches AuthenticationLimits.SignInMaxFailures inside SignInWindowMinutes may go on and locks the address for SignInLockMinutes; an attempt during a lock does not extend it. A right password clears the count.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage through IDapperHandler.ExecuteScalarAsync with ActionId One.
        /// Response Details: 0 when the attempt may go on, otherwise the seconds the address stays locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>0 when the attempt may go on, otherwise the seconds left.</returns>
        public async Task<int> BeginSignInAttemptAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.MaxFailures, AuthenticationLimits.SignInMaxFailures, DbType.Int32);
            parameters.Add(Params.Authentication.WindowMinutes, AuthenticationLimits.SignInWindowMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.LockMinutes, AuthenticationLimits.SignInLockMinutes, DbType.Int32);
            int seconds = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, parameters, CommandType.StoredProcedure);
            return seconds;
        }

        /// <summary>
        /// Forgets the failed sign-ins of an e-mail address.
        /// </summary>
        /// <remarks>
        /// Purpose: A right password starts the count again.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.ClearSignInFailuresAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Removes the counter of the address.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage through IDapperHandler.ExecuteScalarAsync with ActionId Three.
        /// Response Details: None.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>A task that completes when the counter is removed.</returns>
        public async Task ClearSignInFailuresAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
