namespace CatholicConnect.Event.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Event microservice.
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server (the password is encrypted and compared in the database), issues tokens through
    ///   IJwtTokenGenerator, checks rights on the server and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, ICfrLaunchRouter launchRouter, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu and rights.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: Loads the account with the role of the token; a missing, disabled or locked account answers UnAuthorized.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new SessionResult
                    {
                        User = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName },
                        Roles = lookup.Roles,
                        Menu = lookup.Menu
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in user may use a feature, reading the right fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every Event API action.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read/Write allows everything; Read Only allows an action that does not change data; Deny refuses (logged as a warning).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden with "You do not have permission to perform this action."; InternalServerError (logged).
        /// </remarks>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(EventFeature feature, bool requiresWrite)
        {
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
                    var right = (AccessRight)await repository.GetAccessRightAsync((int)feature);
                    bool allowed = right == AccessRight.ReadWrite || (!requiresWrite && right == AccessRight.ReadOnly);
                    if (allowed)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.AccessDenied, userContext.UserId, userContext.RoleId, (int)feature, requiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.AccessCheckFailed, userContext.UserId, (int)feature);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an Event portal user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail, an account that may not use the portal (the SQL rule), an account without a password and a wrong password all
        /// answer UnAuthorized with "Invalid email or password."; only after a correct password is a disabled or locked account told so (Forbidden).
        /// Brute-force protection (test report D56): every wrong password is counted per typed e-mail address; after AuthenticationLimits.SignInMaxFailures within
        /// SignInWindowMinutes the address is locked for SignInLockMinutes and every sign-in, even with the right password, answers Forbidden with "Too many failed sign-in
        /// attempts. Try again in 15 minutes." (the same for a known and an unknown address). A good sign-in clears the count.
        /// The password is compared in SQL Server (AccountCredentialResult.PasswordMatches). The token is issued for the primary role.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() with the e-mail and the password.
        /// Response Details: Success with "Signed in successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string email = input.Email.Trim();
                int lockedSeconds = await repository.GetSignInLockSecondsAsync(email);
                if (lockedSeconds > 0)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = string.Format(CultureInfo.InvariantCulture, EventMessages.SignInLockedOut, MailContents.ExpiryText((int)Math.Ceiling(TimeSpan.FromSeconds(lockedSeconds).TotalMinutes)));
                    return result;
                }

                var lookup = await repository.GetAccountByEmailAsync(email, input.Password);
                var account = lookup.Account;
                if (account is null || !account.PasswordMatches)
                {
                    lockedSeconds = await repository.RecordSignInFailureAsync(email);
                    result.StatusCode = lockedSeconds > 0 ? ErrorCodes.Forbidden : ErrorCodes.UnAuthorized;
                    result.StatusMessage = lockedSeconds > 0
                        ? string.Format(CultureInfo.InvariantCulture, EventMessages.SignInLockedOut, MailContents.ExpiryText((int)Math.Ceiling(TimeSpan.FromSeconds(lockedSeconds).TotalMinutes)))
                        : EventMessages.SignInFailed;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.AccountLocked;
                }
                else
                {
                    await repository.ClearSignInFailuresAsync(email);
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    await launchRouter.RecordSignInAsync(account.UserId, EDApp.Event);
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = EventMessages.SignedInSuccessfully;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Signs an Event portal user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the app.
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> AuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves the e-mail by exchanging the one-time code; the browser never sends it. The account is looked up by that e-mail with no
        /// password (PasswordMatches is not used); an unknown e-mail answers NotFound, a disabled or locked account Forbidden. The token is issued for the
        /// primary role, as at a password sign-in. When the person signed in to the other app last, a hand-over is
        /// stored and the address of that app is answered instead, with nothing issued here (ICfrLaunchRouter); otherwise this app is recorded as the last one. The
        /// other app is opened with a transfer token instead of a CFR code: the e-mail then comes from the redeemed hand-over, and this app is recorded.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() with an empty password.
        /// Response Details: Success with "Signed in successfully." and a LaunchSignInResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The one-time launch code.</param>
        /// <returns>ResultArgs containing the session, the token and the CFR App Switcher values.</returns>
        public async Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                bool fromTransfer = !string.IsNullOrWhiteSpace(input.Transfer);
                var exchange = fromTransfer ? await launchRouter.RedeemTransferAsync(input.Transfer.Trim()) : await launchClient.ExchangeCodeAsync(EDApp.Event, input.Code.Trim());
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = EventMessages.LaunchFailed;
                }
                else
                {
                    string email = exchange.Email.Trim();
                    var lookup = email.Length > AuthenticationLimits.EmailMaxLength ? new AccountLookupResult() : await repository.GetAccountByEmailAsync(email, string.Empty);
                    var account = lookup.Account;
                    string? noAccessUrl = fromTransfer || !(account is null || !account.IsActive) ? null : await launchRouter.GetHandOverUrlAsync(EDApp.Event, exchange);
                    if (noAccessUrl is not null)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = EventMessages.SignedInSuccessfully;
                        result.ResultData = new LaunchSignInResult { RedirectUrl = noAccessUrl, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                    }
                    else if (account is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = EventMessages.LaunchAccountNotFound;
                    }
                    else if (!account.IsActive)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = EventMessages.AccountDisabled;
                    }
                    else if (account.IsLocked)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = EventMessages.AccountLocked;
                    }
                    else
                    {
                        string? redirectUrl = null;
                        if (fromTransfer)
                        {
                            await launchRouter.RecordSignInAsync(account.UserId, EDApp.Event);
                        }
                        else
                        {
                            redirectUrl = await launchRouter.GetRedirectUrlAsync(account.UserId, EDApp.Event, exchange);
                        }

                        if (redirectUrl is not null)
                        {
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = EventMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { RedirectUrl = redirectUrl, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                        else
                        {
                            var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                            var token = tokenGenerator.CreateToken(user);
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = EventMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches the signed-in user to another role the user holds and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The role menu of the header.
        /// Request Flow: AuthenticationController.SwitchRole() -> AuthenticationService.SwitchRoleAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SwitchRoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role the account does not hold answers Forbidden with "You do not hold this role.".
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() with the requested role.
        /// Response Details: Success with "Role changed successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role to switch to.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        public async Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, input.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.RoleId != input.RoleId || !lookup.Roles.Exists(role => role.RoleId == input.RoleId))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.RoleNotHeld;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = EventMessages.RoleChanged;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SwitchRoleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the password of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: AuthenticationController.ChangePassword() -> AuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.
        /// Validation Details: ChangePasswordDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The account must be active and unlocked; the procedure then checks the current password and encrypts the new one in
        /// SQL Server, so no row changed means the current password is wrong (UnprocessableEntity); only the signed-in user's own password can
        /// change. After a change (QA D71) the user's token cut-off is set to now, so every token issued before it is refused, and the answer carries a fresh
        /// session and token for the caller, who replaces the old token with it.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync(), ChangePasswordAsync() and SetTokenCutoffAsync().
        /// Response Details: Success with "Password changed successfully." and a SignInResult; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = rows > 0 ? EventMessages.PasswordChanged : EventMessages.CurrentPasswordIncorrect;
                    if (rows > 0)
                    {
                        // QA D71: every token issued before this moment stops working (a whole second, as the token's issue time is); the session that changed the password gets a fresh token.
                        var now = DateTime.UtcNow;
                        await repository.SetTokenCutoffAsync(now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)));
                        var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                        var token = tokenGenerator.CreateToken(user);
                        result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
