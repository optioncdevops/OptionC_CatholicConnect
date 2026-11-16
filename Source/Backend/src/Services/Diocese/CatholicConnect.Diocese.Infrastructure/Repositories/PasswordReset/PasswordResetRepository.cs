namespace CatholicConnect.Diocese.Infrastructure.Repositories.PasswordReset
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPasswordResetRepository over Diocese.usp_PasswordReset_Manage. No try/catch, no logging and no ResultArgs: the service owns those.
    /// </summary>
    public class PasswordResetRepository(IDapperHandler dapperHandler): IPasswordResetRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a reset token for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password request.
        /// Request Flow: IPasswordResetService.ForgotPasswordAsync() -> PasswordResetRepository.CreateTokenAsync() -> SQL Server.
        /// Validation Details: None; the e-mail was validated before the action ran.
        /// Business Logic: The procedure finds an account that may sign in to the Diocese portal, applies the request limit, marks the earlier unused tokens of the account as used and stores the new hash in one transaction.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.One (create a token) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account the mail is for, or null when there is no usable account or its request limit is reached.
        /// </remarks>
        /// <param name="email">The e-mail address typed by the user.</param>
        /// <param name="tokenHash">The SHA-256 hash of the new token as lower-case hexadecimal.</param>
        /// <returns>The account the mail is for, or null.</returns>
        public async Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.MaxRequests, PasswordResetLimits.MaxRequests, DbType.Int32);
            parameters.Add(Params.Authentication.WindowMinutes, PasswordResetLimits.WindowMinutes, DbType.Int32);
            var user = await dapperHandler.QueryFirstOrDefaultAsync<PasswordResetUserResult>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return user;
        }

        /// <summary>
        /// Replaces the password of the account of a reset token and consumes the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: IPasswordResetService.ResetPasswordAsync() -> PasswordResetRepository.ResetPasswordAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: One transaction; the token is consumed by one UPDATE, so it works once even under two concurrent calls; the procedure encrypts the password (dbo.usp_Password_Encrypt).
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.Two (reset the password) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the password was replaced, 0 when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password; the procedure encrypts it.</param>
        /// <returns>The number of passwords replaced (1 or 0).</returns>
        public async Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.NewPassword, newPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
