namespace CatholicConnect.ParishAcutis.Application.Services.Authentication
{
    /// <summary>
    /// Business-logic implementation of IAuthenticationService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Acts on the password check made in SQL Server (the password is encrypted and compared in the database), issues tokens through
    ///   IJwtTokenGenerator, checks rights on the server, reads the own photo of the signed-in user through IFileHandlerService and owns every ResultArgs.
    /// </summary>
    public class AuthenticationService(IAuthenticationRepository repository, IJwtTokenGenerator tokenGenerator, IFileHandlerService fileHandler, UserContextData userContext, ILogger<AuthenticationService> logger): IAuthenticationService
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

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only contact panel of the profile page.
        /// Request Flow: AuthenticationController.GetProfile() -> AuthenticationService.GetProfileAsync() -> IAuthenticationRepository.GetProfileAsync().
        /// Validation Details: None; the user is the one in the token, never a value of the request.
        /// Business Logic: The account must be active and unlocked (the same check as the session); only the profile of the signed-in user is read, so no User Details right is needed.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> GetProfileAsync()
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
                    var profile = await repository.GetProfileAsync();
                    result.StatusCode = profile is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = profile is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = profile;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of the signed-in user as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo in the page header and on the profile page.
        /// Request Flow: AuthenticationController.GetMyPhoto() -> AuthenticationService.GetMyPhotoAsync() -> IAuthenticationRepository.GetProfileAsync().
        /// Validation Details: None; the user is the one in the token, never a value of the request.
        /// Business Logic: The account must be active and unlocked; the file is read from the user photo folder under the service file root; no photo or a missing file answers NotFound.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByIdAsync() and GetProfileAsync().
        /// Response Details: Success with the image file; UnAuthorized; NotFound with "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> GetMyPhotoAsync()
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
                    var profile = await repository.GetProfileAsync();
                    string? fileName = profile?.PhotoFileName;
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(UserFilePaths.PhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.MyPhotoFileMissing, userContext.UserId);
                    }

                    if (fileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(fileName), UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? UserFilePaths.PngContentType : UserFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetMyPhotoFailed, userContext.UserId);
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
        /// The password is compared in SQL Server (AccountCredentialResult.PasswordMatches).
        /// After an allowed sign-in the client address, the browser and the time are written to the login history and the last sign-in of the user is set; a failure to
        /// write them is logged and never blocks the sign-in, and a refused attempt is not recorded.
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountByEmailAsync() with the e-mail and the password, then RecordLoginAsync().
        /// Response Details: Success with "Signed In Successfully." and a SignInResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <param name="client">The client address and browser of the request, or null when unknown.</param>
        /// <returns>ResultArgs containing the session and the token.</returns>
        public async Task<ResultArgs> SignInAsync(SignInDTO input, SignInClientDTO? client = null)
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
                    try
                    {
                        await repository.RecordLoginAsync(user.UserId, client);
                    }
                    catch (Exception recordException)
                    {
                        AppLogger.LogError(logger, recordException, ParishAcutisLogMessages.RecordLoginFailed, user.UserId);
                    }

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
        /// Business Logic: The account must be active and unlocked; the new password must differ from the current one (UnprocessableEntity
        /// "The New Password Must Be Different From The Current Password."; the legacy refused it too); the procedure then checks the current password
        /// and encrypts the new one in SQL Server, so no row changed means the current password is wrong (UnprocessableEntity); only the signed-in
        /// user's own password can change (the legacy reset-any-password path is gone).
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
                var lookup = userContext.UserId > 0 ? await repository.GetAccountByIdAsync() : new AccountLookupResult();
                var account = lookup.Account;
                if (account is null || !account.IsActive || account.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (string.Equals(input.CurrentPassword, input.NewPassword, StringComparison.Ordinal))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ParishAcutisMessages.NewPasswordSameAsCurrent;
                }
                else
                {
                    int rows = await repository.ChangePasswordAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = rows > 0 ? ParishAcutisMessages.PasswordChanged : ParishAcutisMessages.CurrentPasswordIncorrect;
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
