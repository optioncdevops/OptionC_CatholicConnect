namespace CatholicConnect.Event.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Event microservice.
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
        /// Reads how long an e-mail address is still locked after too many wrong passwords.
        /// </summary>
        /// <remarks>
        /// Purpose: The check run before a password is compared, so a locked address is refused even with the right password.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetSignInLockSecondsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure looks the typed e-mail address up in Event.SignInThrottle (also an unknown address, so nothing tells whether an account exists).
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 1 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The seconds still locked, 0 when the address is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds still locked.</returns>
        public async Task<int> GetSignInLockSecondsAsync(string email)
        {
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, ThrottleParameters(DefaultNumber.One, email), CommandType.StoredProcedure);
        }

        /// <summary>
        /// Counts one wrong password of an e-mail address and locks it when the limit is reached.
        /// </summary>
        /// <remarks>
        /// Purpose: The brute-force protection of the sign-in form.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.RecordSignInFailureAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: AuthenticationLimits.SignInMaxFailures wrong passwords within SignInWindowMinutes lock the address for SignInLockMinutes.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 2 and the three limits through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The seconds the address is now locked, 0 when it is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds the address is locked after this failure.</returns>
        public async Task<int> RecordSignInFailureAsync(string email)
        {
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, ThrottleParameters(DefaultNumber.Two, email), CommandType.StoredProcedure);
        }

        /// <summary>
        /// Forgets the wrong passwords of an e-mail address after a good sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: A user who signs in correctly starts again with an empty count.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.ClearSignInFailuresAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Deletes the row of the address in Event.SignInThrottle.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 3 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: None.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>A task that completes when the count is cleared.</returns>
        public async Task ClearSignInFailuresAsync(string email)
        {
            await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SignInThrottleManage, ThrottleParameters(DefaultNumber.Three, email), CommandType.StoredProcedure);
        }

        /// <summary>
        /// Builds the parameters of Event.usp_SignInThrottle_Manage: the action, the e-mail address and the three limits.
        /// </summary>
        /// <param name="action">The ActionId of the procedure.</param>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The parameters.</returns>
        private static DynamicParameters ThrottleParameters(DefaultNumber action, string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.MaxFailures, AuthenticationLimits.SignInMaxFailures, DbType.Int32);
            parameters.Add(Params.Authentication.WindowMinutes, AuthenticationLimits.SignInWindowMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.LockMinutes, AuthenticationLimits.SignInLockMinutes, DbType.Int32);
            return parameters;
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
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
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
        /// Purpose: The server-side permission check run before every Event API action.
        /// Request Flow: IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish, user and role of UserContextData; the procedure re-reads the account.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Event.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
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
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationChangePassword, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Ends every session of the signed-in user that was issued before the given time.
        /// </summary>
        /// <remarks>
        /// Purpose: After a password change the other sessions of the user must stop working (QA D71).
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.SetTokenCutoffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The user is the signed-in user (UserContextData.UserId); the procedure only moves the cut-off forward.
        /// Repository Interaction: Runs StoredProcedure.TokenCutoffManage with ActionId 1 through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the cut-off is stored.
        /// </remarks>
        /// <param name="validFromUtc">Tokens issued before this time (UTC) are refused from now on.</param>
        /// <returns>The procedure's result.</returns>
        public async Task<int> SetTokenCutoffAsync(DateTime validFromUtc)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.ValidFromUtc, validFromUtc, DbType.DateTime2);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.TokenCutoffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
