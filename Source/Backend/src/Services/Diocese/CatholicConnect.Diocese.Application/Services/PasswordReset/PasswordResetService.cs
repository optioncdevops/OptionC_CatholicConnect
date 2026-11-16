namespace CatholicConnect.Diocese.Application.Services.PasswordReset
{
    /// <summary>
    /// Business-logic implementation of IPasswordResetService for the Diocese microservice.
    /// Service Responsibility:
    /// - Makes the one-time token, hashes it (HashEncryption.Sha256Hex) so only the hash is stored, mails the reset link through ISmtpMailService, and owns every ResultArgs.
    /// - The token is never returned in an answer and never written to a log; the answer of a reset request is the same neutral text whether or not the e-mail belongs to an account.
    /// </summary>
    public class PasswordResetService(IPasswordResetRepository repository, ISmtpMailService mailService, IOptions<PasswordResetSetting> options, ILogger<PasswordResetService> logger): IPasswordResetService
    {
        #region POST Methods

        /// <summary>
        /// Starts a password reset for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Request Flow: AuthenticationController.ForgotPassword() -> PasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a 32-byte random token and stores only its SHA-256 hash; when the e-mail belongs to an account that may sign in and is under its request limit, mails the reset link (PasswordReset:ResetUrl plus "token=") through the shared mail service. A mail that is switched off or fails is logged and does not change the answer. The answer is the same neutral message in every case, so it never says which e-mails exist.
        /// Repository Interaction: Calls IPasswordResetRepository.CreateTokenAsync().
        /// Response Details: Success with "If The E-Mail Belongs To An Account, A Reset Link Has Been Sent."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>ResultArgs with the neutral answer.</returns>
        public async Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string token = HashEncryption.CreateToken(PasswordResetLimits.TokenByteLength);
                var user = await repository.CreateTokenAsync(input.Email.Trim(), HashEncryption.Sha256Hex(token));
                if (user is not null)
                {
                    string baseUrl = options.Value.ResetUrl;
                    if (baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.PasswordResetUrlMissing);
                    }
                    else
                    {
                        try
                        {
                            string link = baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token;
                            bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes), user.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, DioceseLogMessages.PasswordResetMailNotSent, user.UserId);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, DioceseLogMessages.PasswordResetMailFailed, user.UserId);
                        }
                    }
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = DioceseMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ForgotPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: AuthenticationController.ResetPassword() -> PasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action (the same password rules as the change of a password).
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction, so a token works once even under two concurrent calls; no row changed means an unknown, used or expired token (logged without the token).
        /// Repository Interaction: Calls IPasswordResetRepository.ResetPasswordAsync().
        /// Response Details: Success with "Password Reset Successfully."; UnprocessableEntity with "The Reset Link Is Invalid Or Has Expired."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int rows = await repository.ResetPasswordAsync(HashEncryption.Sha256Hex(input.Token.Trim()), input.NewPassword);
                if (rows > 0)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DioceseMessages.PasswordResetSuccessful;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, DioceseLogMessages.ResetTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DioceseMessages.ResetLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ResetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
