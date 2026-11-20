namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalUserService for the Diocese microservice (Congregation portal, Provincial only).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Users page, re-checks that the caller is a Provincial (CongregationAccessFilter checked it fresh too), makes the invite and reset tokens (only
    ///   their hash is stored, the link goes by mail) and maps the procedure outcomes to the catalog messages.
    /// </summary>
    public class PortalUserService(IPortalUserRepository repository, ISmtpMailService mailService, IOptionsMonitor<PasswordResetSetting> options, UserContextData userContext, ILogger<PortalUserService> logger): IPortalUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users page of the portal.
        /// Request Flow: PortalUserController.GetUsers() -> PortalUserService.GetUserListAsync() -> IPortalUserRepository.GetUserListAsync().
        /// Validation Details: PortalUserQueryDTOValidator ran before the action; the caller must be a Provincial of a congregation.
        /// Business Logic: The accounts of the congregation within the token's province (Provincials are listed, read only).
        /// Repository Interaction: Calls IPortalUserRepository.GetUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetUserListAsync(PortalUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    result.ResultData = await repository.GetUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetUsersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one account in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog of the Users page.
        /// Request Flow: PortalUserController.GetUser() -> PortalUserService.GetUserByIdAsync() -> IPortalUserRepository.GetUserByIdAsync().
        /// Validation Details: The caller must be a Provincial of a congregation.
        /// Business Logic: An account of another congregation or province answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPortalUserRepository.GetUserByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The account identifier.</param>
        /// <returns>ResultArgs containing the account.</returns>
        public async Task<ResultArgs> GetUserByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    var user = await repository.GetUserByIdAsync(id);
                    result.StatusCode = user is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = user is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = user;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetUserFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a Local Superior of a house: creates the account and mails the invite link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Invite User dialog of the Users page.
        /// Request Flow: PortalUserController.SaveUser() -> PortalUserService.AddUserAsync() -> IPortalUserRepository.AddUserAsync() -> ISmtpMailService.
        /// Validation Details: PortalUserBaseDTOValidator ran before the action; the caller must be a Provincial of a congregation.
        /// Business Logic: The account starts with a random password nobody knows; a 32-byte invite token (only its SHA-256 hash is stored, valid 7 days) is mailed as a link to the
        /// reset page (CongregationPasswordReset:ResetUrl). A missing address or a mail switched off / failed is logged and does not undo the account (the Provincial can send a new
        /// link with Reset Password). Outcomes: Created with the new id and "Saved Successfully.", Conflict for a used e-mail, UnprocessableEntity for a house outside the scope.
        /// Repository Interaction: Calls IPortalUserRepository.AddUserAsync().
        /// Response Details: Created; UnAuthorized; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The names, e-mail and house.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddUserAsync(PortalUserBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    string token = HashEncryption.CreateToken(PasswordResetLimits.TokenByteLength);
                    int saved = await repository.AddUserAsync(input, CommonMethods.GenerateRandomPassword(CongregationPortalLimits.InvitePasswordLength), HashEncryption.Sha256Hex(token));
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CongregationUserOutcome)saved switch
                    {
                        CongregationUserOutcome.EmailExists => (ErrorCodes.Conflict, CongregationPortalMessages.EmailExists),
                        CongregationUserOutcome.HouseInvalid => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.HouseInvalid),
                        CongregationUserOutcome.ProvinceInvalid or CongregationUserOutcome.CongregationNotFound or CongregationUserOutcome.NotFound or CongregationUserOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                    if (saved > 0)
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
                                bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(input.FirstName, link, CongregationPortalLimits.InviteExpiryMinutes), input.Email.Trim());
                                if (!sent)
                                {
                                    AppLogger.LogInformation(logger, null, CongregationPortalLogMessages.LinkMailNotSent, saved);
                                }
                            }
                            catch (Exception mailException)
                            {
                                AppLogger.LogError(logger, mailException, CongregationPortalLogMessages.LinkMailFailed, saved);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SaveUserFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users page.
        /// Request Flow: PortalUserController.UpdateUser() -> PortalUserService.UpdateUserAsync() -> IPortalUserRepository.UpdateUserAsync().
        /// Validation Details: PortalUserDTOValidator ran before the action; the caller must be a Provincial of a congregation.
        /// Business Logic: Only a Local Superior in the scope is changed (a Provincial row, another province or congregation answers NotFound); outcomes Success with
        /// "Updated Successfully.", Conflict for a used e-mail, UnprocessableEntity for a house outside the scope.
        /// Repository Interaction: Calls IPortalUserRepository.UpdateUserAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateUserAsync(PortalUserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    int saved = await repository.UpdateUserAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationUserOutcome)saved switch
                    {
                        CongregationUserOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CongregationUserOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationUserOutcome.EmailExists => (ErrorCodes.Conflict, CongregationPortalMessages.EmailExists),
                        CongregationUserOutcome.HouseInvalid => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.HouseInvalid),
                        CongregationUserOutcome.ProvinceInvalid or CongregationUserOutcome.CongregationNotFound => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.UpdateUserFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deactivates a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users page.
        /// Request Flow: PortalUserController.DeactivateUser() -> PortalUserService.DeactivateUserAsync() -> IPortalUserRepository.DeactivateUserAsync().
        /// Validation Details: PortalUserIdDTOValidator ran before the action; the caller must be a Provincial of a congregation.
        /// Business Logic: Only a Local Superior in the scope; the account cannot sign in and every open request of it is refused from now on (the access check reads the state on
        /// every request).
        /// Repository Interaction: Calls IPortalUserRepository.DeactivateUserAsync().
        /// Response Details: Success with "User Deactivated Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeactivateUserAsync(PortalUserIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    int done = await repository.DeactivateUserAsync(input.Id);
                    result.StatusCode = done > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done > 0 ? CongregationPortalMessages.UserDeactivated : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.DeactivateUserFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Mails a new password reset link to a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users page (the Provincial never sees or sets the password).
        /// Request Flow: PortalUserController.ResetUserPassword() -> PortalUserService.ResetUserPasswordAsync() -> IPortalUserRepository.ResetUserPasswordAsync() -> ISmtpMailService.
        /// Validation Details: PortalUserIdDTOValidator ran before the action; the caller must be a Provincial of a congregation.
        /// Business Logic: Only a Local Superior in the scope; a new 32-byte token (hash stored, valid 7 days, earlier links spent) is mailed to the account's e-mail. A mail that is
        /// off or fails is logged.
        /// Repository Interaction: Calls IPortalUserRepository.ResetUserPasswordAsync() and GetUserByIdAsync() (the e-mail and first name of the mail).
        /// Response Details: Success with "A Password Reset Link Has Been Sent To The User."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResetUserPasswordAsync(PortalUserIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)CongregationPortalRole.Provincial)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = CongregationPortalMessages.ProvincialOnly;
                }
                else
                {
                    string token = HashEncryption.CreateToken(PasswordResetLimits.TokenByteLength);
                    int done = await repository.ResetUserPasswordAsync(input.Id, HashEncryption.Sha256Hex(token));
                    result.StatusCode = done > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done > 0 ? CongregationPortalMessages.ResetLinkSent : ErrorMessages.NoRecordFound;
                    var user = done > 0 ? await repository.GetUserByIdAsync(input.Id) : null;
                    string baseUrl = options.Get(CongregationPasswordResetSetting.Name).ResetUrl;
                    if (user is not null && baseUrl.Length == 0)
                    {
                        AppLogger.LogWarning(logger, null, CongregationPortalLogMessages.ResetUrlMissing);
                    }
                    else if (user is not null)
                    {
                        try
                        {
                            string link = baseUrl + (baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "token=" + token;
                            bool sent = await mailService.SendMailAsync(MailContents.PasswordResetSubject, MailContents.PasswordResetLink(user.FirstName, link, CongregationPortalLimits.InviteExpiryMinutes), user.Email);
                            if (!sent)
                            {
                                AppLogger.LogInformation(logger, null, CongregationPortalLogMessages.LinkMailNotSent, user.Id);
                            }
                        }
                        catch (Exception mailException)
                        {
                            AppLogger.LogError(logger, mailException, CongregationPortalLogMessages.LinkMailFailed, user.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.ResetUserPasswordFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
