namespace CatholicConnect.Congregation.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Congregation microservice.
    /// Infrastructure Responsibility:
    /// - Calls Congregation.usp_Authentication_Manage and Congregation.usp_PasswordReset_Manage through IDapperHandler; the signed-in account comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a congregation account by its e-mail with the outcome of the password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in of the Congregation portal.
        /// Request Flow: AuthenticationService.SignInAsync() -> AuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared in SQL Server and never returned.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no congregation account has the e-mail.</returns>
        public async Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var account = await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads a congregation account by its identifier (no password check).
        /// </summary>
        /// <remarks>
        /// Purpose: The profile, the password change and the access check before every portal action.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account is read fresh, never trusted from the token.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is not a congregation account.</returns>
        public async Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var account = await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads the right of a portal role on a menu feature (the congregation's row, else the default row, else 0 Deny).
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter).
        /// Request Flow: AuthenticationService.CheckFeatureAccessAsync() -> AuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service passes the congregation and role of the account it has just re-read.
        /// Business Logic: Resolved in SQL Server; the feature's IsActive is not read, so an inactive menu entry still guards its actions.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only or 0 Deny.
        /// </remarks>
        /// <param name="congregationId">The congregation of the account.</param>
        /// <param name="portalRole">The portal role of the account (1 Provincial, 2 Local Superior).</param>
        /// <param name="featureId">The feature (CongregationFeature).</param>
        /// <returns>The access right.</returns>
        public async Task<int> GetAccessRightAsync(int congregationId, int portalRole, int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, congregationId, DbType.Int32);
            parameters.Add(Params.Common.PortalRole, portalRole, DbType.Byte);
            parameters.Add(Params.Common.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightManage, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads the menu of a portal role: the active features with Read/Write or Read Only, ordered for the sidebar.
        /// </summary>
        /// <remarks>
        /// Purpose: The menu answered with the sign-in and the session.
        /// Request Flow: AuthenticationService.SignInAsync() / GetSessionAsync() -> AuthenticationRepository.GetMenuAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most 14 rows (Congregation.ModuleFeature); no paging.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: The menu entries in sidebar order.
        /// </remarks>
        /// <param name="congregationId">The congregation of the account.</param>
        /// <param name="portalRole">The portal role of the account.</param>
        /// <returns>The menu entries.</returns>
        public async Task<List<MenuFeatureResult>> GetMenuAsync(int congregationId, int portalRole)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, congregationId, DbType.Int32);
            parameters.Add(Params.Common.PortalRole, portalRole, DbType.Byte);
            var menu = await dapperHandler.QueryAsync<MenuFeatureResult>(StoredProcedure.ModuleRightManage, parameters, CommandType.StoredProcedure);
            return [.. menu];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the time of a successful sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: The Last Sign In column of the Users page.
        /// Request Flow: AuthenticationService.SignInAsync() -> AuthenticationRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: dbo.CongregationUser.LastSignInAt = now (UTC).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> RecordSignInAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Replaces the signed-in account's password when the current one is right.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form of My Profile.
        /// Request Flow: AuthenticationService.ChangePasswordAsync() -> AuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: ChangePasswordDTOValidator ran before the action.
        /// Business Logic: The account is UserContextData.UserId; the current password is checked and the new one encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 changed, 0 not changed.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>1 changed, 0 the current password is wrong.</returns>
        public async Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Stores the hash of a new reset token for the account of an e-mail when it may sign in and is under its request limit.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the portal.
        /// Request Flow: AuthenticationService.ForgotPasswordAsync() -> AuthenticationRepository.CreateResetTokenAsync() -> SQL Server.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: The limits (expiry, requests per window) come from PasswordResetLimits; only the hash reaches the database.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account to mail, or null.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The account to mail, or null.</returns>
        public async Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Common.MaxRequests, PasswordResetLimits.MaxRequests, DbType.Int32);
            parameters.Add(Params.Common.WindowMinutes, PasswordResetLimits.WindowMinutes, DbType.Int32);
            var user = await dapperHandler.QueryFirstOrDefaultAsync<ResetUserResult>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return user;
        }

        /// <summary>
        /// Consumes a reset or invite token and sets the new password in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password page of the portal (also the first password of an invited Local Superior).
        /// Request Flow: AuthenticationService.ResetPasswordAsync() -> AuthenticationRepository.ResetPasswordAsync() -> SQL Server.
        /// Validation Details: ResetPasswordDTOValidator ran before the action.
        /// Business Logic: The token works once, even under two concurrent calls.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 reset, 0 refused.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>1 reset, 0 the token is unknown, used or expired.</returns>
        public async Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.NewPassword, newPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
