namespace CatholicConnect.Donor.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the Donor microservice.
    /// Service Responsibility:
    /// - Acts on the password check, the roles, the organisation and the licence worked out in SQL Server (Donor.usp_Authentication_GetUser),
    ///   issues tokens through IJwtTokenGenerator, checks roles on the server and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, ICfrLaunchClient launchClient, ICfrLaunchRouter launchRouter, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: Loads the account with the role and the organisation of the token. A missing, deleted or deactivated account, one
        /// with no role it may work with, or one whose role or organisation is no longer the token's (licence ended, membership removed)
        /// answers UnAuthorized, so the client signs in again. An Admin who still has to choose an organisation gets the organisations and no menu.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.OrganizationId, userContext.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || account.IsDeactivated || !account.CanSignIn || account.RoleId != userContext.RoleId || account.OrganizationId != userContext.OrganizationId)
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
                        User = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName, OrganizationId = account.OrganizationId, OrganizationName = account.OrganizationName },
                        Roles = lookup.Roles,
                        Menu = lookup.Menu,
                        Organizations = lookup.Organizations,
                        RequiresOrganization = account.RequiresOrganization
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in user may run an action limited to some roles, reading the access fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side role check before every guarded Donor API action (DonorRoleAccessFilter).
        /// Request Flow: DonorRoleAccessFilter -> AuthenticationService.CheckRoleAccessAsync() -> IAuthenticationRepository.HasAccessAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The role of the token must be one of the allowed roles, and Donor.usp_Authentication_GetAccess must confirm that the
        /// account is still active and holds that role in the organisation of the token with an active licence (a token limited to the
        /// organisation choice has organisation 0, so it is refused). A refusal is logged as a warning.
        /// Repository Interaction: Calls IAuthenticationRepository.HasAccessAsync().
        /// Response Details: Success; UnAuthorized; Forbidden with "You Do Not Have Permission To Perform This Action."; InternalServerError (logged).
        /// </remarks>
        /// <param name="roles">The roles the action allows.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckRoleAccessAsync(IReadOnlyCollection<DonorRole> roles)
        {
            ArgumentNullException.ThrowIfNull(roles);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (roles.Contains((DonorRole)userContext.RoleId) && await repository.HasAccessAsync())
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.AccessDenied, userContext.UserId, userContext.RoleId, userContext.OrganizationId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.AccessCheckFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a donor-app user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail and a wrong password both answer UnAuthorized with "Invalid Email Or Password." (no default
        /// password, no bypass: the password is compared in SQL Server). Only after a correct password: a deactivated account is refused
        /// (Forbidden, the legacy text), and an account with no role it may work with now (no active licence) is refused (Forbidden). The token
        /// carries the global role and its organisation; an Admin of several active organisations gets RequiresOrganization, the list to
        /// choose from, no menu, and a token with organisation 0 that the role check refuses everywhere until SelectOrganization replaces it.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() with the trimmed e-mail and the password.
        /// Response Details: Success with "Signed In Successfully." (or "Choose The Organization To Work With.") and a SignInResult;
        /// UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = await repository.GetAccountByEmailAsync(input.Email.Trim(), input.Password);
                var account = lookup.Account;
                if (account is null || !account.PasswordMatches)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = DonorMessages.SignInFailed;
                }
                else if (account.IsDeactivated)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.AccountDeactivated;
                }
                else if (!account.CanSignIn)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.LicenceInactive;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName, OrganizationId = account.OrganizationId, OrganizationName = account.OrganizationName };
                    await launchRouter.RecordSignInAsync(account.UserId, EDApp.Donor);
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = account.RequiresOrganization ? DonorMessages.ChooseOrganization : DonorMessages.SignedInSuccessfully;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Organizations = lookup.Organizations, RequiresOrganization = account.RequiresOrganization, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Chooses the organisation an Admin works in and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation chooser after the sign-in of an Admin of several organisations, and the organisation switch of an Admin.
        /// Request Flow: AuthenticationController.SelectOrganization() -> AuthenticationService.SelectOrganizationAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SelectOrganizationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The account is read with the role Admin and the organisation asked for; the procedure keeps the organisation only
        /// when it is an active organisation where the user is Admin, so any other answer means it is not allowed (Forbidden).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() with DonorRole.Admin.
        /// Response Details: Success with "Organization Selected Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs containing the new session and token.</returns>
        public async Task<ResultArgs> SelectOrganizationAsync(SelectOrganizationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, input.OrganizationId, (int)DonorRole.Admin) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || account.IsDeactivated || !account.CanSignIn)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.RoleId != (int)DonorRole.Admin || account.OrganizationId != input.OrganizationId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.OrganizationNotAllowed;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName, OrganizationId = account.OrganizationId, OrganizationName = account.OrganizationName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.OrganizationSelected;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Organizations = lookup.Organizations, RequiresOrganization = account.RequiresOrganization, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SelectOrganizationFailed, input.OrganizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Signs a donor-app user in from the CFR app hub.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the app.
        /// Request Flow: AuthenticationController.AuthenticateLaunch() -> AuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync().
        /// Validation Details: CfrLaunchDTOValidator ran before the action.
        /// Business Logic: CFR proves the e-mail by exchanging the one-time code; the browser never sends it. The account is looked up by that e-mail with no
        /// password (PasswordMatches is not used); an unknown e-mail answers NotFound, a deactivated account or one without an active licence Forbidden. An
        /// Admin of several organisations gets the same organisation choice as at a password sign-in. When the person signed in to the other app last, a hand-over
        /// is stored and the address of that app is answered instead, with nothing issued here (ICfrLaunchRouter); otherwise this app is recorded as the last one. The
        /// other app is opened with a transfer token instead of a CFR code: the e-mail then comes from the redeemed hand-over, and this app is recorded.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() with an empty password.
        /// Response Details: Success with "Signed In Successfully." (or the organisation choice text) and a LaunchSignInResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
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
                var exchange = fromTransfer ? await launchRouter.RedeemTransferAsync(input.Transfer.Trim()) : await launchClient.ExchangeCodeAsync(EDApp.Donor, input.Code.Trim());
                if (exchange is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = DonorMessages.LaunchFailed;
                }
                else
                {
                    string email = exchange.Email.Trim();
                    var lookup = email.Length > AuthenticationLimits.EmailMaxLength ? new AccountLookupResult() : await repository.GetAccountByEmailAsync(email, string.Empty);
                    var account = lookup.Account;
                    string? noAccessUrl = fromTransfer || !(account is null || account.IsDeactivated || !account.CanSignIn) ? null : await launchRouter.GetHandOverUrlAsync(EDApp.Donor, exchange);
                    if (noAccessUrl is not null)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.SignedInSuccessfully;
                        result.ResultData = new LaunchSignInResult { RedirectUrl = noAccessUrl, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                    }
                    else if (account is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = DonorMessages.LaunchAccountNotFound;
                    }
                    else if (account.IsDeactivated)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = DonorMessages.AccountDeactivated;
                    }
                    else if (!account.CanSignIn)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = DonorMessages.LicenceInactive;
                    }
                    else
                    {
                        string? redirectUrl = null;
                        if (fromTransfer)
                        {
                            await launchRouter.RecordSignInAsync(account.UserId, EDApp.Donor);
                        }
                        else
                        {
                            redirectUrl = await launchRouter.GetRedirectUrlAsync(account.UserId, EDApp.Donor, exchange);
                        }

                        if (redirectUrl is not null)
                        {
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = DonorMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { RedirectUrl = redirectUrl, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                        else
                        {
                            var user = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName, OrganizationId = account.OrganizationId, OrganizationName = account.OrganizationName };
                            var token = tokenGenerator.CreateToken(user);
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = account.RequiresOrganization ? DonorMessages.ChooseOrganization : DonorMessages.SignedInSuccessfully;
                            result.ResultData = new LaunchSignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Organizations = lookup.Organizations, RequiresOrganization = account.RequiresOrganization, Token = token.Token, ExpiresAt = token.ExpiresAt, CfrUserId = exchange.CfrUserId, CfrEmail = email, CfrLaunchToken = exchange.Token, CfrProductId = exchange.ProductId };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.LaunchSignInFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches the signed-in user to another role the user holds and issues a token for it.
        /// </summary>
        /// <remarks>
        /// Purpose: The role switch of the header: Admin to Donor and back (legacy switch-role; the SuperAdmin role was retired by script 070).
        /// Request Flow: AuthenticationController.SwitchRole() -> AuthenticationService.SwitchRoleAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: SwitchRoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role the account does not hold answers Forbidden with "You Do Not Hold This Role." (the legacy switched to any
        /// role; role 1 is refused by the validator since script 070). The organisation of the token is kept when the user holds the new role there; otherwise the procedure
        /// picks the role's organisation (Donor: the home organisation; Admin: the only one, or RequiresOrganization).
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
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.OrganizationId, input.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || account.IsDeactivated || !account.CanSignIn)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.RoleId != input.RoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.RoleNotHeld;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName, OrganizationId = account.OrganizationId, OrganizationName = account.OrganizationName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.RoleChanged;
                    result.ResultData = new SignInResult { User = user, Roles = lookup.Roles, Menu = lookup.Menu, Organizations = lookup.Organizations, RequiresOrganization = account.RequiresOrganization, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SwitchRoleFailed, userContext.UserId);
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
        /// Business Logic: The account must exist and not be deactivated; the procedure then checks the current password and encrypts the new
        /// one in SQL Server, so no row changed means the current password is wrong (UnprocessableEntity). Only the signed-in user's own
        /// password can change.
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
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync(userContext.UserId, userContext.OrganizationId, userContext.RoleId) : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || account.IsDeactivated)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = rows > 0 ? DonorMessages.PasswordChanged : DonorMessages.CurrentPasswordIncorrect;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
