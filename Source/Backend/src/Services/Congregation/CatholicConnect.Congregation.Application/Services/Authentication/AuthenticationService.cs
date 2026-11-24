namespace CatholicConnect.Congregation.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Congregation microservice (the Congregation portal, Religious Congregations RC6).
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server, issues Congregation tokens through IJwtTokenGenerator, checks the account fresh on every portal action, runs the
    ///   forgot / reset password flow (only the hash of a token is stored, the link goes by mail) and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ISmtpMailService mailService, IOptionsMonitor<PasswordResetSetting> options, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region Mapping

        /// <summary>
        /// Maps an account read from the database to the user of the session answer (roleId and roleName as in the other portals).
        /// </summary>
        /// <param name="account">The account.</param>
        /// <returns>The session user.</returns>
        public static SessionUserResult ToSessionUser(AccountResult account)
        {
            ArgumentNullException.ThrowIfNull(account);
            return new SessionUserResult
            {
                UserId = account.UserId,
                Email = account.Email,
                FirstName = account.FirstName,
                LastName = account.LastName,
                RoleId = account.Role,
                RoleName = account.Role == (int)CongregationPortalRole.Provincial ? CongregationMessages.ProvincialRoleName : CongregationMessages.LocalSuperiorRoleName,
                CongregationId = account.CongregationId,
                CongregationName = account.CongregationName,
                CongregationType = account.CongregationType,
                ProvinceId = account.ProvinceId,
                ProvinceName = account.ProvinceName,
                HouseId = account.HouseId,
                HouseName = account.HouseName,
                DioceseName = account.CongregationName
            };
        }

        #endregion Mapping

        #region GET Methods

        /// <summary>
        /// Returns the signed-in account (the same object as the sign-in answer's user).
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile of the portal, and the refresh of the session after a reload.
        /// Request Flow: AuthenticationController.GetProfile() -> AuthenticationService.GetProfileAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a congregation account (UserContextData.UserId and CongregationId greater than 0).
        /// Business Logic: The account is read fresh; a missing, inactive or locked account answers UnAuthorized.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a AccountResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a AccountResult.</returns>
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
                    result.ResultData = new AccountResult { UserId = account.UserId, FirstName = account.FirstName, LastName = account.LastName, Email = account.Email, Role = account.Role, CongregationId = account.CongregationId, CongregationName = account.CongregationName, CongregationType = account.CongregationType, ProvinceId = account.ProvinceId, ProvinceName = account.ProvinceName, HouseId = account.HouseId, HouseName = account.HouseName };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the session of the signed-in account: the user, its one role and the menu of that role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu (the Authentication/GetSession of the other portals).
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync(), GetMenuAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: The account is read fresh; a missing, inactive or locked account answers UnAuthorized; the menu is the one of the account's role.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetMenuAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        public async Task<ResultArgs> GetSessionAsync()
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
                    var user = ToSessionUser(account);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new SessionResult { User = user, Roles = [new RoleResult { RoleId = user.RoleId, RoleName = user.RoleName }], Menu = await repository.GetMenuAsync(account.CongregationId, account.Role) };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use a menu feature: the account is active, the token still matches it, a Provincial-only action
        /// is asked by a Provincial, and the role's right on the feature allows the action.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter), backend-api-standards 0.21: the account and the right are re-read on
        /// every request, as the Diocese and Parish services do.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccountByIdAsync(), GetAccessRightAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A missing, inactive or locked account answers UnAuthorized; a role, congregation, province or house that changed since the token was issued answers
        /// UnAuthorized with "Your Access Has Changed. Please Sign In Again." (the scope always comes from the token, so a stale token must not keep its old scope); a Local
        /// Superior on a Provincial-only action answers Forbidden with "Only A Provincial May Perform This Action."; then Read/Write allows everything, Read Only allows an
        /// action that does not change data, Deny refuses with Forbidden (refusals logged as warnings).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="access">The feature of the action, whether it changes data and whether only a Provincial may run it.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            ArgumentNullException.ThrowIfNull(access);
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
                    AppLogger.LogWarning(logger, null, CongregationLogMessages.SessionOutdated, userContext.UserId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = CongregationMessages.SessionOutdated;
                }
                else if (access.ProvincialOnly && account.Role != (int)CongregationPortalRole.Provincial)
                {
                    AppLogger.LogWarning(logger, null, CongregationLogMessages.AccessDenied, userContext.UserId, account.Role, (int)CongregationPortalRole.Provincial);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationMessages.ProvincialOnly;
                }
                else
                {
                    var right = (AccessRight)await repository.GetAccessRightAsync(account.CongregationId, account.Role, (int)access.Feature);
                    bool allowed = right == AccessRight.ReadWrite || (!access.RequiresWrite && right == AccessRight.ReadOnly);
                    if (allowed)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, CongregationLogMessages.FeatureDenied, userContext.UserId, account.Role, (int)access.Feature, access.RequiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.AccessCheckFailed, userContext.UserId);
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
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password both answer UnAuthorized with "Invalid Email Or Password."; only after a correct password is an inactive or locked
        /// account told so (Forbidden). The sign-in time is recorded; the token carries the account's congregation, province, house and role.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() and RecordSignInAsync().
        /// Response Details: Success with "Signed In Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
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
                    result.StatusMessage = CongregationMessages.SignInFailed;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationMessages.AccountLocked;
                }
                else
                {
                    var user = new AccountResult { UserId = account.UserId, FirstName = account.FirstName, LastName = account.LastName, Email = account.Email, Role = account.Role, CongregationId = account.CongregationId, CongregationName = account.CongregationName, CongregationType = account.CongregationType, ProvinceId = account.ProvinceId, ProvinceName = account.ProvinceName, HouseId = account.HouseId, HouseName = account.HouseName };
                    var token = tokenGenerator.CreateToken(user);
                    await repository.RecordSignInAsync(user.UserId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = CongregationMessages.SignedInSuccessfully;
                    var sessionUser = ToSessionUser(account);
                    result.ResultData = new SignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, User = sessionUser, Roles = [new RoleResult { RoleId = sessionUser.RoleId, RoleName = sessionUser.RoleName }], Menu = await repository.GetMenuAsync(account.CongregationId, account.Role) };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SignInFailed);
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
        /// Request Flow: AuthenticationController.ChangePassword() -> AuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action (8 to 40 characters, upper, lower, digit, special, typed twice).
        /// Business Logic: The account must still be active; the current password is checked in SQL Server.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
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
                    result.StatusMessage = rows > 0 ? CongregationMessages.PasswordChanged : CongregationMessages.CurrentPasswordIncorrect;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.ChangePasswordFailed, userContext.UserId);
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
        /// Request Flow: AuthenticationController.ForgotPassword() -> AuthenticationService.ForgotPasswordAsync() -> IAuthenticationRepository.CreateResetTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a 32-byte random token and stores only its SHA-256 hash; when the e-mail belongs to a congregation account that may sign in and is under its request
        /// limit, mails the link (PasswordReset:ResetUrl plus "token="). A missing address, a mail switched off or a failed send is logged and does not change the answer.
        /// Repository Interaction: Calls IAuthenticationRepository.CreateResetTokenAsync().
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
                    string baseUrl = options.CurrentValue.ResetUrl;
                    if (baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, CongregationLogMessages.ResetUrlMissing);
                    }
                    else
                    {
                        try
                        {
                            string link = baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token;
                            bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes), user.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, CongregationLogMessages.LinkMailNotSent, user.UserId);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, CongregationLogMessages.LinkMailFailed, user.UserId);
                        }
                    }
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = CongregationMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.ForgotPasswordFailed);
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
        /// Request Flow: AuthenticationController.ResetPassword() -> AuthenticationService.ResetPasswordAsync() -> IAuthenticationRepository.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator ran before the action.
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction (single use).
        /// Repository Interaction: Calls IAuthenticationRepository.ResetPasswordAsync().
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
                    result.StatusMessage = CongregationMessages.PasswordResetSuccessful;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, CongregationLogMessages.ResetTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = CongregationMessages.ResetLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.ResetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
