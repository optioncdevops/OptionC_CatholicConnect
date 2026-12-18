namespace CatholicConnect.Parish.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Parish microservice.
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server (the password is encrypted and compared in the database), issues tokens through
    ///   IJwtTokenGenerator, checks rights on the server and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu and rights.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: Loads the account with the role and the parish of the token; a missing, disabled or locked account answers UnAuthorized, and so does a token
        /// whose parish the user may no longer work in (a parish switched to that left the cluster, or a right withdrawn: the procedure falls back to the own parish).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.RoleId, userContext.ParishId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked || account.ParishId != userContext.ParishId)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in user may use a feature, reading the right fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every Parish API action.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read/Write allows everything; Read Only allows an action that does not change data; Deny refuses (logged as a warning).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden with "You Do Not Have Permission To Perform This Action."; InternalServerError (logged).
        /// </remarks>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(ParishFeature feature, bool requiresWrite)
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
                        AppLogger.LogWarning(logger, null, ParishLogMessages.AccessDenied, userContext.UserId, userContext.RoleId, (int)feature, requiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.AccessCheckFailed, userContext.UserId, (int)feature);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a parish user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: Every attempt is counted before its password is checked, and the AuthenticationLimits.SignInMaxFailures-th locks the address for SignInLockMinutes: the sign-in is refused before the password
        /// is checked, for an address without an account too, so the answer never says whether an account exists. An unknown e-mail, an account without a password and a wrong password all answer UnAuthorized with
        /// "Invalid Email Or Password."; only after a correct password is a disabled or locked account, or a member under 18, told so (Forbidden).
        /// The password is compared in SQL Server (AccountCredentialResult.PasswordMatches). The token is issued for the primary role.
        /// Repository Interaction: Calls IAuthenticationRepository.BeginSignInAttemptAsync(), GetAccountByEmailAsync() with the e-mail and the password, and GetSignInLockSecondsAsync() after a wrong password or ClearSignInFailuresAsync() after a sign-in.
        /// Response Details: Success with "Signed In Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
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
                int lockedSeconds = await repository.BeginSignInAttemptAsync(email);
                if (lockedSeconds > 0)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = string.Format(CultureInfo.InvariantCulture, ParishMessages.SignInLockedOut, MailContents.ExpiryText((int)Math.Ceiling(TimeSpan.FromSeconds(lockedSeconds).TotalMinutes)));
                    return result;
                }

                var lookup = await repository.GetAccountByEmailAsync(email, input.Password);
                var account = lookup.Account;
                if (account is null || !account.PasswordMatches)
                {
                    lockedSeconds = await repository.GetSignInLockSecondsAsync(email);
                    result.StatusCode = lockedSeconds > 0 ? ErrorCodes.Forbidden : ErrorCodes.UnAuthorized;
                    result.StatusMessage = lockedSeconds > 0
                        ? string.Format(CultureInfo.InvariantCulture, ParishMessages.SignInLockedOut, MailContents.ExpiryText((int)Math.Ceiling(TimeSpan.FromSeconds(lockedSeconds).TotalMinutes)))
                        : ParishMessages.SignInFailed;
                }
                else if (account.IsUnderAge)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.AccountUnderAge;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.AccountLocked;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    await repository.ClearSignInFailuresAsync(email);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.SignedInSuccessfully;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SignInFailed);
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
        /// Business Logic: A role the account does not hold answers Forbidden with "You Do Not Hold This Role." (the legacy portal accepted any role).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() with the requested role.
        /// Response Details: Success with "Role Changed Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role to switch to.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        public async Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, input.RoleId, userContext.ParishId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.RoleId != input.RoleId || !lookup.Roles.Exists(role => role.RoleId == input.RoleId))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.RoleNotHeld;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.RoleChanged;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SwitchRoleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches the signed-in user to another parish of the cluster the user's own parish belongs to and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish switch of the Cluster Dashboard (a cluster parish pastor works in every parish of the cluster).
        /// Request Flow: AuthenticationController.SwitchParish() -> AuthenticationService.SwitchParishAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SwitchParishDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The account is loaded with the token's role and the requested parish; the procedure (script 856) keeps the requested parish only when it is
        /// the own parish or a live parish of the own parish's live cluster and the role has Read/Write on the Cluster Dashboard, otherwise it answers the own parish, so
        /// an answer in another parish is refused with Forbidden "You Cannot Work In This Parish." (logged as a warning). The role does not change; the menu and the
        /// rights stay those of the own parish.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() with the token's role and the requested parish.
        /// Response Details: Success with "Parish Changed Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The parish to switch to.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        public async Task<ResultArgs> SwitchParishAsync(SwitchParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.RoleId, input.ParishId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.ParishId != input.ParishId)
                {
                    AppLogger.LogWarning(logger, null, ParishLogMessages.SwitchParishRefused, userContext.UserId, input.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.ParishNotInCluster;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.ParishChanged;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SwitchParishFailed, userContext.UserId, input.ParishId);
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
        /// change (the legacy reset-any-password path is gone).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
        /// Response Details: Success with "Password Changed Successfully."; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.RoleId, userContext.ParishId) : new AccountLookupResult();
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
                    result.StatusMessage = rows > 0 ? ParishMessages.PasswordChanged : ParishMessages.CurrentPasswordIncorrect;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Signs in with the one-time transfer an Acutis administrator made, as the administrator of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The auto-login page of the Parish portal, opened from the Acutis portal ("Sign In As").
        /// Request Flow: AuthenticationController.ConsumeLoginTransfer() -> AuthenticationService.ConsumeLoginTransferAsync() -> IAuthenticationRepository.
        /// Validation Details: ConsumeLoginTransferDTOValidator ran before the action (the id must not be empty).
        /// Business Logic: The transfer is consumed first (single use, two minutes, this portal only); the account must then exist, belong to this portal, be active and unlocked, and signs in with its primary role; the answer is the same as the sign-in (token, user, roles, menu). Every failure gives the same UnAuthorized answer, so nothing is revealed.
        /// Repository Interaction: Calls IAuthenticationRepository.ConsumeLoginTransferAsync() and GetAccountByIdAsync().
        /// Response Details: Success with a SignInResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The transfer id.</param>
        /// <returns>ResultArgs with the session and the access token.</returns>
        public async Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                int userId = await repository.ConsumeLoginTransferAsync(input.TransferId);
                var lookup = userId > 0 ? await repository.GetAccountByIdAsync(userId, (int)DefaultNumber.Zero, (int)DefaultNumber.Zero) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    AppLogger.LogWarning(logger, null, ParishLogMessages.LoginTransferRefused);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, DioceseId = account.DioceseId, DioceseName = account.DioceseName, ParishId = account.ParishId, ParishName = account.ParishName, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    AppLogger.LogInformation(logger, null, ParishLogMessages.LoginTransferSignedIn, user.UserId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.SignedInSuccessfully;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ConsumeLoginTransferFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
