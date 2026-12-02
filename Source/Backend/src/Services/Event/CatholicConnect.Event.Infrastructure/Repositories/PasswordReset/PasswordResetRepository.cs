namespace CatholicConnect.Event.Infrastructure.Repositories.PasswordReset
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPasswordResetRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Runs Event.usp_PasswordReset_Manage through IDapperHandler with the names of Params and the limits of PasswordResetLimits.
    /// </summary>
    public class PasswordResetRepository(IDapperHandler dapperHandler): IPasswordResetRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a reset token for an e-mail when the account may reset and is within the rate limit.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Request Flow: PasswordResetService.ForgotPasswordAsync() -> PasswordResetRepository.CreateTokenAsync() -> Event.usp_PasswordReset_Manage.
        /// Validation Details: None; ForgotPasswordDTOValidator ran before.
        /// Business Logic: Passes the expiry (24 hours) and the rate limit (3 requests in 15 minutes) from PasswordResetLimits.
        /// Repository Interaction: Event.usp_PasswordReset_Manage ActionId 1 (DefaultNumber.One) with @Email, @TokenHash, @ExpiryMinutes, @MaxRequests and @WindowMinutes.
        /// Response Details: The account to mail, or null.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 of the token as lower-case hexadecimal.</param>
        /// <returns>The account, or null.</returns>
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
        /// Consumes a reset token and sets the new password.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: PasswordResetService.ResetPasswordAsync() -> PasswordResetRepository.ResetPasswordAsync() -> Event.usp_PasswordReset_Manage.
        /// Validation Details: None; ResetPasswordDTOValidator ran before.
        /// Business Logic: None.
        /// Repository Interaction: Event.usp_PasswordReset_Manage ActionId 2 (DefaultNumber.Two) with @TokenHash and @NewPassword.
        /// Response Details: 1 when the password was replaced, 0 otherwise.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The rows changed.</returns>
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
