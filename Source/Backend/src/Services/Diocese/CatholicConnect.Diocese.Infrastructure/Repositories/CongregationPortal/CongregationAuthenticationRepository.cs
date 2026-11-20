namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationAuthenticationRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationAuthentication_Manage and dbo.usp_CongregationPasswordReset_Manage through IDapperHandler; the signed-in account comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationAuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a congregation account by its e-mail with the outcome of the password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in of the Congregation portal.
        /// Request Flow: CongregationAuthenticationService.SignInAsync() -> CongregationAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared in SQL Server and never returned.
        /// Repository Interaction: Runs StoredProcedure.CongregationAuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no congregation account has the e-mail.</returns>
        public async Task<CongregationCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var account = await dapperHandler.QueryFirstOrDefaultAsync<CongregationCredentialResult>(StoredProcedure.CongregationAuthenticationManage, parameters, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads a congregation account by its identifier (no password check).
        /// </summary>
        /// <remarks>
        /// Purpose: The profile, the password change and the access check before every portal action.
        /// Request Flow: CongregationAuthenticationService -> CongregationAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account is read fresh, never trusted from the token.
        /// Repository Interaction: Runs StoredProcedure.CongregationAuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is not a congregation account.</returns>
        public async Task<CongregationCredentialResult?> GetAccountByIdAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            var account = await dapperHandler.QueryFirstOrDefaultAsync<CongregationCredentialResult>(StoredProcedure.CongregationAuthenticationManage, parameters, CommandType.StoredProcedure);
            return account;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the time of a successful sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: The Last Sign In column of the Users page.
        /// Request Flow: CongregationAuthenticationService.SignInAsync() -> CongregationAuthenticationRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: dbo.CongregationUser.LastSignInAt = now (UTC).
        /// Repository Interaction: Runs StoredProcedure.CongregationAuthenticationManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> RecordSignInAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CongregationAuthenticationManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Replaces the signed-in account's password when the current one is right.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form of My Profile.
        /// Request Flow: CongregationAuthenticationService.ChangePasswordAsync() -> CongregationAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: ChangePasswordDTOValidator ran before the action.
        /// Business Logic: The account is UserContextData.UserId; the current password is checked and the new one encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.CongregationAuthenticationManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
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
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CongregationAuthenticationManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Stores the hash of a new reset token for the account of an e-mail when it may sign in and is under its request limit.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the portal.
        /// Request Flow: CongregationAuthenticationService.ForgotPasswordAsync() -> CongregationAuthenticationRepository.CreateResetTokenAsync() -> SQL Server.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: The limits (expiry, requests per window) come from PasswordResetLimits; only the hash reaches the database.
        /// Repository Interaction: Runs StoredProcedure.CongregationPasswordResetManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account to mail, or null.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The account to mail, or null.</returns>
        public async Task<CongregationResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Common.MaxRequests, PasswordResetLimits.MaxRequests, DbType.Int32);
            parameters.Add(Params.Common.WindowMinutes, PasswordResetLimits.WindowMinutes, DbType.Int32);
            var user = await dapperHandler.QueryFirstOrDefaultAsync<CongregationResetUserResult>(StoredProcedure.CongregationPasswordResetManage, parameters, CommandType.StoredProcedure);
            return user;
        }

        /// <summary>
        /// Consumes a reset or invite token and sets the new password in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password page of the portal (also the first password of an invited Local Superior).
        /// Request Flow: CongregationAuthenticationService.ResetPasswordAsync() -> CongregationAuthenticationRepository.ResetPasswordAsync() -> SQL Server.
        /// Validation Details: ResetPasswordDTOValidator ran before the action.
        /// Business Logic: The token works once, even under two concurrent calls.
        /// Repository Interaction: Runs StoredProcedure.CongregationPasswordResetManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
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
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CongregationPasswordResetManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
