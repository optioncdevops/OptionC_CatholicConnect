namespace CatholicConnect.ParishAcutis.Application.Contracts.PasswordReset
{
    /// <summary>
    /// Service contract of the forgot / reset password flow of the Acutis portal. All three actions are anonymous (the user cannot sign in), so none of them
    /// reads UserContextData; they never return a token, a password or a hash.
    /// </summary>
    public interface IPasswordResetService
    {
        #region POST Methods

        /// <summary>
        /// Starts a password reset for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a token, stores its hash, and mails the reset link only when the e-mail belongs to an account that may sign in and its request limit is not reached; the answer is the same in every case.
        /// Repository Interaction: Calls IPasswordResetRepository.CreateTokenAsync().
        /// Response Details: Success with the neutral message; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input);

        /// <summary>
        /// Checks that a reset token is still usable.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the reset page tell an expired link from a usable one before the user types a password.
        /// Validation Details: ValidateResetTokenDTOValidator ran before the action.
        /// Business Logic: The token is hashed here and looked up by its hash.
        /// Repository Interaction: Calls IPasswordResetRepository.GetValidTokenAsync().
        /// Response Details: Success; UnprocessableEntity with one message for an unknown, used or expired token; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ValidateResetTokenAsync(ValidateResetTokenDTO input);

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Validation Details: ResetPasswordDTOValidator ran before the action (the same password rules as the change of a password).
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction, so a token works once.
        /// Repository Interaction: Calls IPasswordResetRepository.ResetPasswordAsync().
        /// Response Details: Success; UnprocessableEntity with one message for an unknown, used or expired token; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input);

        #endregion POST Methods
    }
}
