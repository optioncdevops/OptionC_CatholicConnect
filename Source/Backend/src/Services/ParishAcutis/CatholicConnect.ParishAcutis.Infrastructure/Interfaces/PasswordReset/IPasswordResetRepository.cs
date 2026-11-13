namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.PasswordReset
{
    /// <summary>
    /// Repository contract of the forgot / reset password flow of the Acutis portal. It only calls ParishAcutis.usp_PasswordReset_Manage; it knows tokens
    /// only by their SHA-256 hash and never returns a password, a hash or a token.
    /// </summary>
    public interface IPasswordResetRepository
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
        Task<PasswordResetUserResult?> GetValidTokenAsync(string tokenHash);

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
        Task<PasswordResetUserResult?> CreateTokenAsync(string email, string tokenHash);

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
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
