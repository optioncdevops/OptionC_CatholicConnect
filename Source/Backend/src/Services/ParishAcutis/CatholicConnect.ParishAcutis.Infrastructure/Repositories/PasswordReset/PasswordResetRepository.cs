namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.PasswordReset
{
    /// <summary>
    /// Dapper implementation of IPasswordResetRepository over ParishAcutis.usp_PasswordReset_Manage. No try/catch, no logging and no ResultArgs: the service owns those.
    /// </summary>
    public class PasswordResetRepository(IDapperHandler dapperHandler): IPasswordResetRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a reset token by its hash.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the reset page ask whether its link is still usable.
        /// Repository Interaction: Calls ParishAcutis.usp_PasswordReset_Manage with ActionId Two.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <returns>The account of the token, or null when it is unknown, used, expired or its account may not sign in.</returns>
        public async Task<PasswordResetUserResult?> GetValidTokenAsync(string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            var user = await dapperHandler.QueryFirstOrDefaultAsync<PasswordResetUserResult>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return user;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a reset token for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password request.
        /// Repository Interaction: Calls ParishAcutis.usp_PasswordReset_Manage with ActionId One; earlier unused tokens of the account are marked used in the same transaction.
        /// </remarks>
        /// <param name="email">The e-mail address typed by the user.</param>
        /// <param name="tokenHash">The SHA-256 hash of the new token as lower-case hexadecimal.</param>
        /// <returns>The account the mail is for, or null when there is no usable account or its request limit is reached.</returns>
        public async Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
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
        /// Repository Interaction: Calls ParishAcutis.usp_PasswordReset_Manage with ActionId Three; one transaction, single use.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password; the procedure encrypts it.</param>
        /// <returns>1 when the password was replaced, 0 when the token is unknown, used or expired.</returns>
        public async Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.NewPassword, newPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
