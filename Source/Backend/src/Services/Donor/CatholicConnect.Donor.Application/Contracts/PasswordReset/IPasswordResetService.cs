namespace CatholicConnect.Donor.Application.Contracts.PasswordReset
{
    /// <summary>
    /// Service contract of the forgot / reset password flow of the Donor app: a one-time token whose hash only is stored, sent by mail.
    /// Acts as the business-logic layer between AuthenticationController and IPasswordResetRepository.
    /// </summary>
    public interface IPasswordResetService
    {
        #region POST Methods

        /// <summary>
        /// Starts the forgot-password flow for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form (legacy checkexists-donor, which returned the token to the caller).
        /// Request Flow: AuthenticationController.ForgotPassword() -> IPasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync().
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Always the same neutral answer; the link goes only by mail (and, in Development only, to the log).
        /// Repository Interaction: Calls IPasswordResetRepository.CreateTokenAsync().
        /// Response Details: ResultArgs with Success and the neutral message, or InternalServerError.
        /// </remarks>
        /// <param name="input">The e-mail.</param>
        /// <returns>ResultArgs with the neutral message.</returns>
        Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input);

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form (legacy Update-password, which set any user's password with no token check).
        /// Request Flow: AuthenticationController.ResetPassword() -> IPasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action (token, strength rule).
        /// Business Logic: The token is used once and expires after 24 hours.
        /// Repository Interaction: Calls IPasswordResetRepository.ResetPasswordAsync().
        /// Response Details: ResultArgs with Success, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input);

        #endregion POST Methods
    }
}
