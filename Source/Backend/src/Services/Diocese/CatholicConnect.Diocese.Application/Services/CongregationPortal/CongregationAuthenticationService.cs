namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of ICongregationAuthenticationService for the Diocese microservice (the Congregation portal, Religious Congregations RC6).
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server, issues Congregation tokens through ICongregationTokenGenerator, checks the account fresh on every portal action, runs the
    ///   forgot / reset password flow (only the hash of a token is stored, the link goes by mail) and owns every ResultArgs.
    /// </summary>
    public class CongregationAuthenticationService(ICongregationAuthenticationRepository repository, ICongregationTokenGenerator tokenGenerator, ISmtpMailService mailService, IOptionsMonitor<PasswordResetSetting> options, UserContextData userContext, ILogger<CongregationAuthenticationService> logger): ICongregationAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account (the same object as the sign-in answer's user).
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile of the portal, and the refresh of the session after a reload.
        /// Request Flow: CongregationAuthenticationController.GetProfile() -> CongregationAuthenticationService.GetProfileAsync() -> ICongregationAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a congregation account (UserContextData.UserId and CongregationId greater than 0).
        /// Business Logic: The account is read fresh; a missing, inactive or locked account answers UnAuthorized.
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a CongregationAccountResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a CongregationAccountResult.</returns>
        public async Task<ResultArgs> GetProfileAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 && userContext.CongregationId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new CongregationAccountResult { UserId = account.UserId, FirstName = account.FirstName, LastName = account.LastName, Email = account.Email, Role = account.Role, CongregationId = account.CongregationId, CongregationName = account.CongregationName, CongregationType = account.CongregationType, ProvinceId = account.ProvinceId, ProvinceName = account.ProvinceName, HouseId = account.HouseId, HouseName = account.HouseName };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use the portal (and has the required role), and that the token still matches it.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side access check before every portal action (CongregationAccessFilter), backend-api-standards 0.21: a role is re-read on every request.
        /// Request Flow: CongregationAccessFilter -> CongregationAuthenticationService.CheckPortalAccessAsync() -> ICongregationAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized; a role, congregation, province or house that changed since the token was issued answers
        /// UnAuthorized with "Your Access Has Changed. Please Sign In Again." (the scope always comes from the token, so a stale token must not keep its old scope); a Local
        /// Superior on a Provincial action answers Forbidden with "Only A Provincial May Perform This Action." (logged as a warning).
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="requiredRole">The role the action needs, or null for any portal role.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckPortalAccessAsync(CongregationPortalRole? requiredRole)
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 && userContext.CongregationId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.CongregationId != userContext.CongregationId || account.Role != userContext.PortalRole || (account.ProvinceId ?? 0) != userContext.ProvinceId || (account.HouseId ?? 0) != userContext.HouseId)
                {
                    AppLogger.LogWarning(logger, null, CongregationPortalLogMessages.SessionOutdated, userContext.UserId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = CongregationPortalMessages.SessionOutdated;
                }
                else if (requiredRole.HasValue && account.Role != (int)requiredRole.Value)
                {
                    AppLogger.LogWarning(logger, null, CongregationPortalLogMessages.AccessDenied, userContext.UserId, account.Role, (int)requiredRole.Value);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.AccessCheckFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a congregation account in and issues the Congregation token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in page of the portal.
        /// Request Flow: CongregationAuthenticationController.SignIn() -> CongregationAuthenticationService.SignInAsync() -> ICongregationAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password both answer UnAuthorized with "Invalid Email Or Password."; only after a correct password is an inactive or locked
        /// account told so (Forbidden). The sign-in time is recorded; the token carries the account's congregation, province, house and role.
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.GetAccountByEmailAsync() and RecordSignInAsync().
        /// Response Details: Success with "Signed In Successfully." and a CongregationSignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a CongregationSignInResult.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var account = await repository.GetAccountByEmailAsync(input.Email.Trim(), input.Password);
                if (account is null || !account.PasswordMatches)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = DioceseMessages.SignInFailed;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DioceseMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DioceseMessages.AccountLocked;
                }
                else
                {
                    var user = new CongregationAccountResult { UserId = account.UserId, FirstName = account.FirstName, LastName = account.LastName, Email = account.Email, Role = account.Role, CongregationId = account.CongregationId, CongregationName = account.CongregationName, CongregationType = account.CongregationType, ProvinceId = account.ProvinceId, ProvinceName = account.ProvinceName, HouseId = account.HouseId, HouseName = account.HouseName };
                    var token = tokenGenerator.CreateToken(user);
                    await repository.RecordSignInAsync(user.UserId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DioceseMessages.SignedInSuccessfully;
                    result.ResultData = new CongregationSignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, User = user };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form of My Profile.
        /// Request Flow: CongregationAuthenticationController.ChangePassword() -> CongregationAuthenticationService.ChangePasswordAsync() -> ICongregationAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action (8 to 40 characters, upper, lower, digit, special, typed twice).
        /// Business Logic: The account must still be active; the current password is checked in SQL Server.
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
        /// Response Details: Success with "Password Changed Successfully."; UnprocessableEntity with "The Current Password Is Incorrect."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 && userContext.CongregationId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = rows > 0 ? DioceseMessages.PasswordChanged : DioceseMessages.CurrentPasswordIncorrect;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail (always the same neutral answer).
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the portal's sign-in page.
        /// Request Flow: CongregationAuthenticationController.ForgotPassword() -> CongregationAuthenticationService.ForgotPasswordAsync() -> ICongregationAuthenticationRepository.CreateResetTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a 32-byte random token and stores only its SHA-256 hash; when the e-mail belongs to a congregation account that may sign in and is under its request
        /// limit, mails the link (CongregationPasswordReset:ResetUrl plus "token="). A missing address, a mail switched off or a failed send is logged and does not change the answer.
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.CreateResetTokenAsync().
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
                var user = await repository.CreateResetTokenAsync(input.Email.Trim(), HashEncryption.Sha256Hex(token));
                if (user is not null)
                {
                    string baseUrl = options.Get(CongregationPasswordResetSetting.Name).ResetUrl;
                    if (baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, CongregationPortalLogMessages.ResetUrlMissing);
                    }
                    else
                    {
                        try
                        {
                            string link = baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token;
                            bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes), user.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, CongregationPortalLogMessages.LinkMailNotSent, user.UserId);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, CongregationPortalLogMessages.LinkMailFailed, user.UserId);
                        }
                    }
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = DioceseMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.ForgotPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password with a reset or invite token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password page of the portal (the link of a forgot-password mail, an invite or a reset by a Provincial).
        /// Request Flow: CongregationAuthenticationController.ResetPassword() -> CongregationAuthenticationService.ResetPasswordAsync() -> ICongregationAuthenticationRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action.
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction (single use).
        /// Repository Interaction: Calls ICongregationAuthenticationRepository.ResetPasswordAsync().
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
                    AppLogger.LogWarning(logger, null, CongregationPortalLogMessages.ResetTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DioceseMessages.ResetLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.ResetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
