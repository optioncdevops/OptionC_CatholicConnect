namespace CatholicConnect.Diocese.Application.Contracts.PasswordReset
{
    /// <summary>
    /// Service contract for the forgot / reset password flow of the Diocese microservice (anonymous: the user cannot sign in).
    /// Acts as the business-logic layer between AuthenticationController and IPasswordResetRepository.
    /// Responsibility:
    /// - Makes a one-time token, keeps only its hash, mails the reset link and wraps every outcome in ResultArgs; the token is never part of an answer.
    /// </summary>
    public interface IPasswordResetService
    {
        #region POST Methods

        /// <summary>
        /// Starts a password reset for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Request Flow: AuthenticationController.ForgotPassword() -> IPasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a random token and stores only its SHA-256 hash; when the e-mail belongs to an account that may sign in and is under its request limit, mails the reset link (PasswordReset:ResetUrl plus "token="). A mail that is switched off or fails is logged and does not change the answer. The answer is the same neutral message in every case, so it never says which e-mails exist.
        /// Repository Interaction: Calls IPasswordResetRepository.CreateTokenAsync().
        /// Response Details: Success with "If The E-Mail Belongs To An Account, A Reset Link Has Been Sent."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input);

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: AuthenticationController.ResetPassword() -> IPasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action (the same password rules as the change of a password).
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction, so a token works once even under two concurrent calls; no row changed means an unknown, used or expired token (logged without the token).
        /// Repository Interaction: Calls IPasswordResetRepository.ResetPasswordAsync().
        /// Response Details: Success with "Password Reset Successfully."; UnprocessableEntity with "The Reset Link Is Invalid Or Has Expired."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input);

        #endregion POST Methods
    }
}
