namespace CatholicConnect.ParishAcutis.Application.Services.User
{
    /// <summary>
    /// Business-logic implementation of IUserService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Acutis user screens, hashes the password, stores and removes the photo files under the service file root,
    ///   maps the procedure outcomes to messages and logs failures.
    /// </summary>
    public class UserService(IUserRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<UserService> logger): IUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Acutis users.
        /// </summary>
        /// <remarks>
        /// Purpose: The user list (server-side paging, search and sort).
        /// Request Flow: UserController.GetUsers() -> UserService.GetUserListAsync() -> IUserRepository.GetUserListAsync().
        /// Validation Details: UserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits); no password or hash is ever returned.
        /// Repository Interaction: Calls IUserRepository.GetUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetUserListAsync(UserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetUsersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the user edit form.
        /// Request Flow: UserController.GetUser() -> UserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted user, or an account that is not an Acutis user, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IUserRepository.GetUserByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs containing the user.</returns>
        public async Task<ResultArgs> GetUserByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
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
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetUserFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the roles an Acutis user can have.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role select of the user form.
        /// Request Flow: UserController.GetRoles() -> UserService.GetRoleListAsync() -> IUserRepository.GetRoleListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The roles of type 4 (Acutis), returned whole.
        /// Repository Interaction: Calls IUserRepository.GetRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRoleListAsync()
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
                    result.ResultData = await repository.GetRoleListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetRolesFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the photo of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the user form and list.
        /// Request Flow: UserController.GetPhoto() -> UserService.GetUserPhotoAsync() -> IUserRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IUserRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        public async Task<ResultArgs> GetUserPhotoAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    string? fileName = await repository.GetPhotoFileNameAsync(id);
                    byte[]? content = fileName is null ? null : await fileHandler.GetFileAsync(UserFilePaths.PhotoFolder, fileName);
                    if (fileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.PhotoFileMissing, id);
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
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetPhotoFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: UserController.SaveUser() -> UserService.AddUserAsync() -> IUserRepository.AddUserAsync().
        /// Validation Details: UserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the password to the procedure, which encrypts it in SQL Server, stores the photo under a server-chosen name, and maps the procedure
        /// outcome: Created with the new id and "Saved Successfully.", Conflict for a used e-mail, UnprocessableEntity for a role, country or state
        /// that is not valid; the photo of a failed save is removed.
        /// Repository Interaction: Calls IUserRepository.AddUserAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new user.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddUserAsync(UserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? photoName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    if (input.Photo is { Length: > 0 })
                    {
                        photoName = await fileHandler.SaveFileAsAsync(input.Photo, UserFilePaths.PhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Photo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.AddUserAsync(input, input.Password, photoName);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (UserSaveStatus)saved.Result switch
                    {
                        UserSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        UserSaveStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.UserRoleInvalid),
                        UserSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        UserSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        UserSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        UserSaveStatus.AdminRoleRestricted => (ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted),
                        UserSaveStatus.OwnRoleChange => (ErrorCodes.Forbidden, ParishAcutisMessages.OwnRoleChangeForbidden),
                        UserSaveStatus.NotFound or UserSaveStatus.Done or UserSaveStatus.LastAdministrator or UserSaveStatus.SelfDelete or UserSaveStatus.OwnStatusChange or UserSaveStatus.OwnPasswordReset => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    staleFile = saved.Result > 0 ? null : photoName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveUserFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = photoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(UserFilePaths.PhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.PhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: UserController.UpdateUser() -> UserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync().
        /// Validation Details: UserUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name and removes the replaced or removed file after the update; maps the
        /// outcome: Success with "Updated Successfully.", NotFound, Conflict for a used e-mail or for the last active administrator,
        /// UnprocessableEntity for an invalid role, country or state; the new photo of a failed update is removed.
        /// Repository Interaction: Calls IUserRepository.UpdateUserAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateUserAsync(UserUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? photoName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    if (input.Photo is { Length: > 0 })
                    {
                        photoName = await fileHandler.SaveFileAsAsync(input.Photo, UserFilePaths.PhotoFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.Photo.FileName).ToLowerInvariant()}");
                    }

                    var saved = await repository.UpdateUserAsync(input, photoName);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)saved.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishAcutisMessages.UserEmailExists),
                        UserSaveStatus.LastAdministrator => (ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator),
                        UserSaveStatus.AdminRoleRestricted => (ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted),
                        UserSaveStatus.OwnRoleChange => (ErrorCodes.Forbidden, ParishAcutisMessages.OwnRoleChangeForbidden),
                        UserSaveStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.UserRoleInvalid),
                        UserSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        UserSaveStatus.InvalidState => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateNotInCountry),
                        UserSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.StateRequired),
                        UserSaveStatus.SelfDelete or UserSaveStatus.OwnStatusChange or UserSaveStatus.OwnPasswordReset => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    staleFile = (UserSaveStatus)saved.Result == UserSaveStatus.Done ? saved.PreviousPhotoFileName : photoName;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateUserFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = photoName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(UserFilePaths.PhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.PhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active / Deactivate action of the user grid.
        /// Request Flow: UserController.UpdateUserStatus() -> UserService.UpdateUserStatusAsync() -> IUserRepository.UpdateUserStatusAsync().
        /// Validation Details: UserStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Activated Successfully." or "Deactivated Successfully.", NotFound, Conflict for the own account
        /// or the last active Acutis Admin, Forbidden for an Acutis Admin account when the caller is not an Acutis Admin.
        /// Repository Interaction: Calls IUserRepository.UpdateUserStatusAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateUserStatusAsync(UserStatusDTO input)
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
                    var changed = await repository.UpdateUserStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)changed.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, input.IsActive ? ParishAcutisMessages.UserActivated : ParishAcutisMessages.UserDeactivated),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.OwnStatusChange => (ErrorCodes.Conflict, ParishAcutisMessages.UserOwnStatusChange),
                        UserSaveStatus.LastAdministrator => (ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator),
                        UserSaveStatus.AdminRoleRestricted => (ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted),
                        UserSaveStatus.EmailExists or UserSaveStatus.InvalidRole or UserSaveStatus.InvalidCountry or UserSaveStatus.InvalidState or UserSaveStatus.StateRequired or UserSaveStatus.SelfDelete or UserSaveStatus.OwnRoleChange or UserSaveStatus.OwnPasswordReset => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateUserStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password popup of the user grid.
        /// Request Flow: UserController.ResetUserPassword() -> UserService.ResetUserPasswordAsync() -> IUserRepository.ResetUserPasswordAsync().
        /// Validation Details: UserPasswordDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the password to the procedure, which encrypts it in SQL Server; maps the outcome: Success with "Password Changed Successfully.", NotFound,
        /// Conflict for the own account (the profile page changes it), Forbidden for an Acutis Admin account when the caller is not an Acutis Admin. The password is never logged.
        /// Repository Interaction: Calls IUserRepository.ResetUserPasswordAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResetUserPasswordAsync(UserPasswordDTO input)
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
                    var changed = await repository.ResetUserPasswordAsync(input);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)changed.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, ParishAcutisMessages.UserPasswordChanged),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.OwnPasswordReset => (ErrorCodes.Conflict, ParishAcutisMessages.UserOwnPasswordReset),
                        UserSaveStatus.AdminRoleRestricted => (ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted),
                        UserSaveStatus.EmailExists or UserSaveStatus.InvalidRole or UserSaveStatus.InvalidCountry or UserSaveStatus.InvalidState or UserSaveStatus.StateRequired or UserSaveStatus.SelfDelete or UserSaveStatus.LastAdministrator or UserSaveStatus.OwnRoleChange or UserSaveStatus.OwnStatusChange => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ResetUserPasswordFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: UserController.DeleteUser() -> UserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully." when deleted, NotFound when there is no such user, Conflict when the
        /// user is the signed-in user or the last active Acutis Admin; the photo file of a deleted user is removed.
        /// Repository Interaction: Calls IUserRepository.DeleteUserAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteUserAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteUserAsync(id);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)deleted.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.SelfDelete => (ErrorCodes.Conflict, ParishAcutisMessages.UserSelfDelete),
                        UserSaveStatus.AdminRoleRestricted => (ErrorCodes.Forbidden, ParishAcutisMessages.AdminRoleRestricted),
                        UserSaveStatus.OwnRoleChange or UserSaveStatus.OwnStatusChange or UserSaveStatus.OwnPasswordReset => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        UserSaveStatus.LastAdministrator => (ErrorCodes.Conflict, ParishAcutisMessages.LastAdministrator),
                        UserSaveStatus.EmailExists or UserSaveStatus.InvalidRole or UserSaveStatus.InvalidCountry or UserSaveStatus.InvalidState or UserSaveStatus.StateRequired => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (UserSaveStatus)deleted.Result == UserSaveStatus.Done ? deleted.PreviousPhotoFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteUserFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(UserFilePaths.PhotoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishAcutisLogMessages.PhotoCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
