namespace CatholicConnect.Diocese.Infrastructure.Interfaces.PasswordReset
{
    /// <summary>
    /// Repository interface for the forgot / reset password flow of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_PasswordReset_Manage calls used by PasswordResetService; only the hash of a token reaches the database; only Result DTOs leave this layer.
    /// </summary>
    public interface IPasswordResetRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a reset token for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password request.
        /// Request Flow: IPasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync() -> SQL Server.
        /// Validation Details: None; the e-mail was validated before the action ran.
        /// Business Logic: The procedure finds an account that may sign in to the Diocese portal, applies the request limit, marks the earlier unused tokens of the account as used and stores the new hash in one transaction.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.One (create a token) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account the mail is for, or null when there is no usable account or its request limit is reached.
        /// </remarks>
        /// <param name="email">The e-mail address typed by the user.</param>
        /// <param name="tokenHash">The SHA-256 hash of the new token as lower-case hexadecimal.</param>
        /// <returns>The account the mail is for, or null.</returns>
        Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Replaces the password of the account of a reset token and consumes the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: IPasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: One transaction; the token is consumed by one UPDATE, so it works once even under two concurrent calls; the procedure encrypts the password (dbo.usp_Password_Encrypt).
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.Two (reset the password) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the password was replaced, 0 when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password; the procedure encrypts it.</param>
        /// <returns>The number of passwords replaced (1 or 0).</returns>
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
