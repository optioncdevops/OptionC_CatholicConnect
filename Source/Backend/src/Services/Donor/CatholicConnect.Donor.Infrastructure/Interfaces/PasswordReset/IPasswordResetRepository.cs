namespace CatholicConnect.Donor.Infrastructure.Interfaces.PasswordReset
{
    /// <summary>
    /// Repository interface of the forgot / reset password flow of the Donor app (Donor.usp_PasswordReset_Manage on the reused
    /// Access.PasswordResetRequests). Only the SHA-256 hash of a token reaches the database.
    /// </summary>
    public interface IPasswordResetRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a reset token for an e-mail when the account may reset and is within the rate limit.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Request Flow: PasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync() -> Donor.usp_PasswordReset_Manage.
        /// Validation Details: None; ForgotPasswordDTOValidator ran before.
        /// Business Logic: None; the procedure invalidates the earlier tokens and stores the hash with a 24-hour expiry.
        /// Repository Interaction: Donor.usp_PasswordReset_Manage ActionId 1 (DefaultNumber.One) with the limits of PasswordResetLimits.
        /// Response Details: The account to mail, or null (unknown, deleted, deactivated or rate-limited).
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 of the token as lower-case hexadecimal.</param>
        /// <returns>The account, or null.</returns>
        Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Consumes a reset token and sets the new password.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: PasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync() -> Donor.usp_PasswordReset_Manage.
        /// Validation Details: None; ResetPasswordDTOValidator ran before.
        /// Business Logic: None; the procedure consumes the token once and encrypts the password.
        /// Repository Interaction: Donor.usp_PasswordReset_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: 1 when the password was replaced, 0 when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>The rows changed.</returns>
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
