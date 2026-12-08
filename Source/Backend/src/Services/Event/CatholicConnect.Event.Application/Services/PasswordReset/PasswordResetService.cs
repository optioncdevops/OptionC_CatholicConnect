namespace CatholicConnect.Event.Application.Services.PasswordReset
{
    /// <summary>
    /// Business-logic implementation of IPasswordResetService for the Event microservice.
    /// Service Responsibility:
    /// - Makes the one-time token (HashEncryption.CreateToken) and its SHA-256 hash, passes only the hash to the repository, sends the link
    ///   by mail (put in IBackgroundMailOutbox and sent by the MailQueueWorker, so the answer never waits for the mail server) and owns every ResultArgs.
    /// </summary>
    public class PasswordResetService(IPasswordResetRepository repository, IBackgroundMailOutbox mailOutbox, IOptions<SmtpMailConfig> mailOptions, IOptions<CorsSetting> corsOptions, IRequestOrigin requestOrigin, IHostEnvironment environment, ILogger<PasswordResetService> logger): IPasswordResetService
    {
        #region POST Methods

        /// <summary>
        /// Starts the forgot-password flow for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the sign-in page.
        /// Request Flow: AuthenticationController.ForgotPassword() -> PasswordResetService.ForgotPasswordAsync() -> IPasswordResetRepository.CreateTokenAsync().
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: A random token is made and only its hash is stored (24-hour expiry, earlier tokens invalidated, 3 requests per 15
        /// minutes). When the procedure returns the account, the link origin + "/reset-password?token=..." is mailed, where origin is the Origin header of the request
        /// (the site the person used, IRequestOrigin) and is used ONLY when it is on the Cors:AllowOrigin list (exact match, letter case ignored), or, in Development, a
        /// loopback address; any other or missing origin builds no link (a client-sent origin that was not checked would let anyone mail a victim a link to another site, and a
        /// link to another product's page can never accept an Event token); the mail is only queued, so an
        /// existing and an unknown address take the same time (test report D65); in Development only the link is also written to the log so the flow can be tried. The answer is
        /// the same neutral message whatever happened, so an e-mail cannot be probed; the token never appears in the answer.
        /// Repository Interaction: Calls IPasswordResetRepository.CreateTokenAsync().
        /// Response Details: Success with the neutral message; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail.</param>
        /// <returns>ResultArgs with the neutral message.</returns>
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
                    string origin = requestOrigin.Origin.Trim().TrimEnd('/');
                    bool trusted = corsOptions.Value.Origins.Contains(origin, StringComparer.OrdinalIgnoreCase)
                        || (environment.IsDevelopment() && Uri.TryCreate(origin, UriKind.Absolute, out var parsedOrigin) && (parsedOrigin.Scheme == Uri.UriSchemeHttps || parsedOrigin.Scheme == Uri.UriSchemeHttp) && parsedOrigin.IsLoopback && parsedOrigin.UserInfo.Length == 0 && parsedOrigin.AbsolutePath == "/");
                    if (origin.Length == 0 || !trusted)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.PasswordResetOriginRefused);
                    }
                    else
                    {
                        string link = origin + PasswordResetLimits.ResetPagePath + "?token=" + token;
                        if (environment.IsDevelopment())
                        {
                            AppLogger.LogInformation(logger, null, EventLogMessages.PasswordResetLinkDevelopment, user.UserId, link);
                        }

                        mailOutbox.Enqueue(new QueuedMail(MailContents.PasswordResetSubjectFor(mailOptions.Value.DisplayName), MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes, mailOptions.Value.DisplayName), user.Email));
                    }
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = EventMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ForgotPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password with a reset token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form opened from the mail link.
        /// Request Flow: AuthenticationController.ResetPassword() -> PasswordResetService.ResetPasswordAsync() -> IPasswordResetRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action.
        /// Business Logic: The hash of the trimmed token is passed; the procedure consumes the token once (even under two concurrent calls)
        /// and encrypts the new password. An unknown, used or expired token answers UnprocessableEntity (logged as a warning).
        /// Repository Interaction: Calls IPasswordResetRepository.ResetPasswordAsync().
        /// Response Details: Success with "Password reset successfully."; UnprocessableEntity with "This Password Reset Link Is Invalid Or
        /// Has Expired."; InternalServerError (logged).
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
                    result.StatusMessage = EventMessages.PasswordResetSuccessful;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, EventLogMessages.ResetTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = EventMessages.ResetLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ResetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
