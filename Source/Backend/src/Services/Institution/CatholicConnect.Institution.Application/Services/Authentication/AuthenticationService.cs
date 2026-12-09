namespace CatholicConnect.Institution.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Institution microservice (the Institution portal, Institutions phase IN2).
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server, chooses the institution (IN19: the one named, the only one, or Choose Your Institution), issues the Institution tokens
    ///   through IJwtTokenGenerator, re-reads the account in its institution on every guarded action, runs the forgot / set password flow (only the hash of a token is stored,
    ///   the link goes by mail) and owns every ResultArgs. Passwords and tokens are never logged or returned.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IMenuRepository menuRepository, IJwtTokenGenerator tokenGenerator, ISmtpMailService mailService, IOptionsMonitor<InstitutionPortalSetting> options, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region Mapping

        /// <summary>
        /// Maps the account in an institution to the user of the session answer (roleId and roleName as in the other portals; the institution name also as dioceseName for the
        /// shared header).
        /// </summary>
        /// <param name="member">The account in its institution.</param>
        /// <returns>The session user.</returns>
        public static SessionUserResult ToSessionUser(AccountInstitutionResult member)
        {
            ArgumentNullException.ThrowIfNull(member);
            return new SessionUserResult
            {
                UserId = member.UserId,
                Email = member.Email,
                FirstName = member.FirstName,
                LastName = member.LastName,
                RoleId = member.PortalRole,
                RoleName = member.PortalRole == (int)InstitutionPortalRole.Admin ? InstitutionMessages.AdminRoleName : InstitutionMessages.StaffRoleName,
                InstitutionId = member.InstitutionId,
                InstitutionName = member.InstitutionName,
                InstitutionTypeId = member.InstitutionTypeId,
                InstitutionTypeName = member.InstitutionTypeName,
                InstitutionDioceseName = member.DioceseName,
                DioceseName = member.InstitutionName
            };
        }

        #endregion Mapping

        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in account in the institution of its token: the user, its role and its menu.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu after a reload (the Authentication/GetSession of the other portals).
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository, IMenuRepository.
        /// Validation Details: The token must carry an account and an institution (a choice token answers UnAuthorized with "Choose Your Institution First.").
        /// Business Logic: The account in the institution is read fresh; a missing, inactive or locked account, a row switched off or a closed institution answers UnAuthorized;
        /// a role that changed since the token was issued answers UnAuthorized with "Your Access Has Changed. Please Sign In Again.".
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountInInstitutionAsync() and IMenuRepository.GetMenuAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a SessionResult.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var member = userContext.UserId > 0 && userContext.InstitutionId > 0 ? await repository.GetAccountInInstitutionAsync(userContext.UserId, userContext.InstitutionId) : null;
                if (userContext.UserId > 0 && userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.InstitutionNotChosen;
                }
                else if (member is null || !member.IsActive || member.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (member.PortalRole != userContext.PortalRole)
                {
                    AppLogger.LogWarning(logger, null, InstitutionLogMessages.SessionOutdated, userContext.UserId, userContext.InstitutionId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.SessionOutdated;
                }
                else
                {
                    var user = ToSessionUser(member);
                    var menu = await menuRepository.GetMenuAsync(new MenuQueryDTO { InstitutionId = member.InstitutionId, InstitutionUserId = member.InstitutionUserId, PortalRole = member.PortalRole });
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new SessionResult { User = user, Roles = [new RoleResult { RoleId = user.RoleId, RoleName = user.RoleName }], Menu = menu };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the institutions the signed-in account may open (Choose Your Institution).
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Your Institution page after a direct sign-in of an account with several institutions (IN19); works with the choice token and a full token.
        /// Request Flow: AuthenticationController.GetInstitutions() -> AuthenticationService.GetInstitutionsAsync() -> IAuthenticationRepository.
        /// Validation Details: The token must carry an account.
        /// Business Logic: The account is read fresh (a missing, inactive or locked account answers UnAuthorized); only active rows of live, active, open institutions are listed.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetInstitutionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of InstitutionOptionResult.</returns>
        public async Task<ResultArgs> GetInstitutionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = await repository.GetInstitutionsAsync(account.UserId);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks, fresh from the database, that the signed-in account may use a menu feature in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action (FeatureAccessFilter), backend-api-standards 0.21: the account, its row and the right are re-read
        /// on every request.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository, IMenuRepository.
        /// Validation Details: The token must carry an account and an institution (a choice token answers UnAuthorized with "Choose Your Institution First.").
        /// Business Logic: A missing, inactive or locked account, a row switched off (IN21) or a closed institution answers UnAuthorized; a role that changed since the token was
        /// issued answers UnAuthorized with "Your Access Has Changed. Please Sign In Again."; then Read/Write allows everything, Read Only allows an action that does not change
        /// data, Deny refuses with Forbidden (refusals logged as warnings).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountInInstitutionAsync() and IMenuRepository.GetAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="access">The feature of the action and whether it changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            ArgumentNullException.ThrowIfNull(access);
            var result = new ResultArgs();
            try
            {
                var member = userContext.UserId > 0 && userContext.InstitutionId > 0 ? await repository.GetAccountInInstitutionAsync(userContext.UserId, userContext.InstitutionId) : null;
                if (userContext.UserId > 0 && userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.InstitutionNotChosen;
                }
                else if (member is null || !member.IsActive || member.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (member.PortalRole != userContext.PortalRole)
                {
                    AppLogger.LogWarning(logger, null, InstitutionLogMessages.SessionOutdated, userContext.UserId, userContext.InstitutionId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.SessionOutdated;
                }
                else
                {
                    var right = (AccessRight)await menuRepository.GetAccessRightAsync(new MenuQueryDTO { InstitutionId = member.InstitutionId, InstitutionUserId = member.InstitutionUserId, PortalRole = member.PortalRole, FeatureId = (int)access.Feature });
                    bool allowed = right == AccessRight.ReadWrite || (!access.RequiresWrite && right == AccessRight.ReadOnly);
                    if (allowed)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, InstitutionLogMessages.FeatureDenied, userContext.UserId, member.PortalRole, (int)access.Feature, access.RequiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.AccessCheckFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an account in with e-mail and password and starts its session.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In page of the portal.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> StartSessionAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password both answer UnAuthorized with "Invalid Email Or Password."; only after a correct password is an inactive or
        /// locked account told so (Forbidden). Then StartSessionAsync with no institution: one institution goes straight in, several answer the choice token.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync(), then StartSessionAsync().
        /// Response Details: the answer of StartSessionAsync; UnAuthorized; Forbidden; InternalServerError (logged).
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
                    result.StatusMessage = InstitutionMessages.SignInFailed;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = InstitutionMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = InstitutionMessages.AccountLocked;
                }
                else
                {
                    result = await StartSessionAsync(new SessionStartDTO { UserId = account.UserId, InstitutionId = (int)DefaultNumber.Zero });
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.SignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Issues the token of the institution the signed-in account chose on Choose Your Institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Your Institution page (IN19).
        /// Request Flow: AuthenticationController.SelectInstitution() -> AuthenticationService.SelectInstitutionAsync() -> StartSessionAsync().
        /// Validation Details: SelectInstitutionDTOValidator ran before the action; the token must carry an account.
        /// Business Logic: The account comes from the token, the institution from the request; StartSessionAsync refuses an institution the account holds no active row for
        /// (another institution's id answers Forbidden).
        /// Repository Interaction: None directly; StartSessionAsync reads the account and its institutions.
        /// Response Details: the answer of StartSessionAsync; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The chosen institution.</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        public async Task<ResultArgs> SelectInstitutionAsync(SelectInstitutionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result = await StartSessionAsync(new SessionStartDTO { UserId = userContext.UserId, InstitutionId = input.InstitutionId });
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.StartSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts the session of an account whose identity is proven (password, CFR launch or a valid token).
        /// </summary>
        /// <remarks>
        /// Purpose: The one place where a token is issued (SignIn, SelectInstitution, the CFR launch), so every way in applies the same account and institution rules (IN19, IN21).
        /// Request Flow: SignInAsync() / SelectInstitutionAsync() / CfrLaunchService.AuthenticateLaunchAsync() -> AuthenticationService.StartSessionAsync() -> repositories.
        /// Validation Details: The caller has proven the account; the institution id is checked here against the account's rows.
        /// Business Logic: The account is read fresh (missing UnAuthorized, inactive or locked Forbidden). An institution named (greater than 0) must be one of the account's active
        /// institutions, else Forbidden "You Do Not Have Access To This Institution."; none named: no institution Forbidden "You Do Not Have Access To Any Active Institution.",
        /// one goes straight in, several answer the choice token (InstitutionId 0, PortalRole 0) with RequiresInstitutionChoice and the list ("Choose Your Institution To
        /// Continue."). The chosen institution's row is re-read; the token carries its id and role; the sign-in time is recorded; the menu is the row's.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync(), GetInstitutionsAsync(), GetAccountInInstitutionAsync(), RecordSignInAsync() and
        /// IMenuRepository.GetMenuAsync().
        /// Response Details: Success with "Signed In Successfully." or "Choose Your Institution To Continue." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and the institution to open (0 = choose automatically).</param>
        /// <returns>ResultArgs containing a SignInResult.</returns>
        public async Task<ResultArgs> StartSessionAsync(SessionStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var account = input.UserId > 0 ? await repository.GetAccountByIdAsync(input.UserId) : null;
                if (account is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = InstitutionMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = InstitutionMessages.AccountLocked;
                }
                else
                {
                    var institutions = await repository.GetInstitutionsAsync(account.UserId);
                    var chosen = input.InstitutionId > 0 ? institutions.Find(option => option.InstitutionId == input.InstitutionId) : institutions.Count == 1 ? institutions[0] : null;
                    var member = chosen is null ? null : await repository.GetAccountInInstitutionAsync(account.UserId, chosen.InstitutionId);
                    if ((input.InstitutionId > 0 && chosen is null) || (chosen is not null && (member is null || !member.IsActive || member.IsLocked)))
                    {
                        AppLogger.LogWarning(logger, null, InstitutionLogMessages.InstitutionDenied, account.UserId, input.InstitutionId);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = InstitutionMessages.InstitutionAccessDenied;
                    }
                    else if (institutions.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = InstitutionMessages.NoInstitutionAccess;
                    }
                    else if (member is null)
                    {
                        var user = new SessionUserResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName };
                        var token = tokenGenerator.CreateToken(user);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = InstitutionMessages.ChooseInstitution;
                        result.ResultData = new SignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, RequiresInstitutionChoice = true, Institutions = institutions, User = user };
                    }
                    else
                    {
                        var user = ToSessionUser(member);
                        var token = tokenGenerator.CreateToken(user);
                        await repository.RecordSignInAsync(member.UserId, member.InstitutionId);
                        var menu = await menuRepository.GetMenuAsync(new MenuQueryDTO { InstitutionId = member.InstitutionId, InstitutionUserId = member.InstitutionUserId, PortalRole = member.PortalRole });
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = InstitutionMessages.SignedInSuccessfully;
                        result.ResultData = new SignInResult { Token = token.Token, ExpiresAt = token.ExpiresAt, User = user, Roles = [new RoleResult { RoleId = user.RoleId, RoleName = user.RoleName }], Menu = menu };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.StartSessionFailed, input.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password page (IN20).
        /// Request Flow: AuthenticationController.ChangePassword() -> AuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action (8 to 40 characters, upper, lower, digit, special, typed twice); FeatureAccessFilter checked the
        /// account in its institution.
        /// Business Logic: The account must still be active and not locked; the current password is checked in SQL Server.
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
                var account = userContext.UserId > 0 && userContext.InstitutionId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId) : null;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = rows > 0 ? InstitutionMessages.PasswordChanged : InstitutionMessages.CurrentPasswordIncorrect;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail (always the same neutral answer).
        /// </summary>
        /// <remarks>
        /// Purpose: The Forgot Password page.
        /// Request Flow: AuthenticationController.ForgotPassword() -> AuthenticationService.ForgotPasswordAsync() -> IAuthenticationRepository.CreateResetTokenAsync() -> ISmtpMailService.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: Makes a 32-byte random token and stores only its SHA-256 hash; when the e-mail belongs to an account that may use the portal and is under its request
        /// limit, mails the link (InstitutionPortal:SetPasswordUrl plus "token="). A missing address, a mail switched off or a failed send is logged and does not change the answer.
        /// Repository Interaction: Calls IAuthenticationRepository.CreateResetTokenAsync().
        /// Response Details: Success with "If The E-Mail Belongs To An Account, A Link To Set A New Password Has Been Sent."; InternalServerError (logged).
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
                    string baseUrl = options.CurrentValue.SetPasswordUrl;
                    if (baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, InstitutionLogMessages.SetPasswordUrlMissing, user.UserId);
                    }
                    else
                    {
                        try
                        {
                            string link = baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token;
                            bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(user.FirstName, link, PasswordResetLimits.ExpiryMinutes), user.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, InstitutionLogMessages.LinkMailNotSent, user.UserId);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, InstitutionLogMessages.LinkMailFailed, user.UserId);
                        }
                    }
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = InstitutionMessages.ForgotPasswordNeutral;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.ForgotPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a password with an invitation or forgot-password token.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password page (the invitation link of IN8 and the forgot-password link).
        /// Request Flow: AuthenticationController.SetPassword() -> AuthenticationService.SetPasswordAsync() -> IAuthenticationRepository.SetPasswordAsync().
        /// Validation Details: SetPasswordDTOValidator ran before the action.
        /// Business Logic: The token is hashed here; the procedure consumes it and replaces the password in one transaction (single use).
        /// Repository Interaction: Calls IAuthenticationRepository.SetPasswordAsync().
        /// Response Details: Success with "Password Set Successfully. You Can Now Sign In."; UnprocessableEntity with "The Link Is Invalid Or Has Expired."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetPasswordAsync(SetPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int rows = await repository.SetPasswordAsync(HashEncryption.Sha256Hex(input.Token.Trim()), input.NewPassword);
                if (rows > 0)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = InstitutionMessages.PasswordSet;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, InstitutionLogMessages.SetPasswordTokenRefused);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = InstitutionMessages.SetPasswordLinkInvalid;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.SetPasswordFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
