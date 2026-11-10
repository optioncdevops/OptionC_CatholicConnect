namespace CatholicConnect.ParishAcutis.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Verifies passwords against their hash, issues tokens through IJwtTokenGenerator, checks rights on the server and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in user: the user, the role and the menu of the role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the client refresh its menu and rights.
        /// Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync() -> IAuthenticationRepository.GetAccountByIdAsync().
        /// Validation Details: The request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: Loads the account of the token; a missing, disabled or locked account answers UnAuthorized.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SessionResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the session.</returns>
        public async Task<ResultArgs> GetSessionAsync()
        {
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync() : new AccountLookupResult();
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
                        User = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName },
                        Roles = [new RoleResult { RoleId = account.RoleId, RoleName = account.RoleName }],
                        Menu = lookup.Menu
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks that the signed-in user may use a feature, reading the right fresh from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every Acutis API action.
        /// Request Flow: FeatureAccessFilter -> AuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read/Write allows everything; Read Only allows an action that does not change data; Deny refuses (logged as a warning).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden with "You Do Not Have Permission To Perform This Action."; InternalServerError (logged).
        /// </remarks>
        /// <param name="feature">The feature of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckFeatureAccessAsync(ParishAcutisFeature feature, bool requiresWrite)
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
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.AccessDenied, userContext.UserId, userContext.RoleId, (int)feature, requiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.AccessCheckFailed, userContext.UserId, (int)feature);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an Acutis user in.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync().
        /// Validation Details: SignInDTOValidator ran before the action.
        /// Business Logic: An unknown e-mail, an account without a password and a wrong password all answer UnAuthorized with
        /// "Invalid Email Or Password."; only after a correct password is a disabled or locked account told so (Forbidden).
        /// The legacy sign-in told "Username is invalid" and "Password is invalid" apart and returned no menu rights for roles without rows.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync().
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
                var lookup = await repository.GetAccountByEmailAsync(input.Email.Trim());
                var account = lookup.Account;
                if (account?.PasswordHash is null || !HashEncryption.VerifyPassword(account.PasswordHash, input.Password))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ParishAcutisMessages.SignInFailed;
                }
                else if (!account.IsActive)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishAcutisMessages.AccountDisabled;
                }
                else if (account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishAcutisMessages.AccountLocked;
                }
                else
                {
                    var user = new AccountBaseResult { UserId = account.UserId, Email = account.Email, FirstName = account.FirstName, LastName = account.LastName, RoleId = account.RoleId, RoleName = account.RoleName };
                    var token = tokenGenerator.CreateToken(user);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishAcutisMessages.SignedInSuccessfully;
                    result.ResultData = new SignInResult { User = user, Roles = [new RoleResult { RoleId = user.RoleId, RoleName = user.RoleName }], Menu = lookup.Menu, Token = token.Token, ExpiresAt = token.ExpiresAt };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SignInFailed);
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
        /// Business Logic: The current password must match the stored hash (UnprocessableEntity otherwise); the new password must differ from the current one
        /// (UnprocessableEntity "The New Password Must Be Different From The Current Password."; the legacy refused it too); the new password is hashed with
        /// HashEncryption.HashPassword; only the signed-in user's own password can change (the legacy reset-any-password path is gone).
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and ChangePasswordAsync().
        /// Response Details: Success with "Password Changed Successfully."; UnAuthorized; UnprocessableEntity; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync() : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account.PasswordHash is null || !HashEncryption.VerifyPassword(account.PasswordHash, input.CurrentPassword))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ParishAcutisMessages.CurrentPasswordIncorrect;
                }
                else if (string.Equals(input.CurrentPassword, input.NewPassword, StringComparison.Ordinal))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ParishAcutisMessages.NewPasswordSameAsCurrent;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(HashEncryption.HashPassword(input.NewPassword));
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = rows > 0 ? ParishAcutisMessages.PasswordChanged : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ChangePasswordFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
