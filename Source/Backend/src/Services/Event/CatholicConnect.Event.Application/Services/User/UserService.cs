namespace CatholicConnect.Event.Application.Services.User
{
    /// <summary>
    /// Business-logic implementation of IUserService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Users page, maps the typed procedure outcomes (UserSaveStatus) to catalog messages and explicit status codes and logs failures;
    ///   the organisation and the caller are the signed-in user's (in the repository), never a value of the request; a password is never logged or returned.
    /// </summary>
    public class UserService(IUserRepository repository, ICfrSyncService cfrSyncService, UserContextData userContext, ILogger<UserService> logger): IUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff users of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Users list.
        /// Request Flow: UserController.GetUsers() -> UserService.GetUserListAsync() -> IUserRepository.GetUserListAsync().
        /// Validation Details: UserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given; an empty page is a normal answer.
        /// Repository Interaction: Calls IUserRepository.GetUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetUsersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff user of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: UserController.GetUserById() -> UserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest with "User Is Invalid.".
        /// Business Logic: A user who is not staff of the organisation answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IUserRepository.GetUserByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the user; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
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
                else if (id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.UserIdInvalid;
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetUserByIdFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: UserController.SaveUser() -> UserService.AddUserAsync() -> IUserRepository.AddUserAsync().
        /// Validation Details: UserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully."; Conflict for an e-mail that already has an account (the account is never
        /// taken over) or that belongs to a removed account; UnprocessableEntity for a value the column cannot store.
        /// Repository Interaction: Calls IUserRepository.AddUserAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The user.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddUserAsync(UserDTO input)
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
                    var saved = await repository.AddUserAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (UserSaveStatus)saved.Result switch
                    {
                        UserSaveStatus.EmailExists => (ErrorCodes.Conflict, EventMessages.UserEmailExists),
                        UserSaveStatus.EmailRemoved => (ErrorCodes.Conflict, EventMessages.UserEmailRemoved),
                        UserSaveStatus.ValueRejected => (ErrorCodes.UnprocessableEntity, EventMessages.UserValueRejected),
                        UserSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.UserRoleInvalid),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.Done or UserSaveStatus.CannotDeleteSelf or UserSaveStatus.LastManager or UserSaveStatus.OtherOrganization or UserSaveStatus.OwnRoleChange => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    if (saved.Result > 0)
                    {
                        // The new staff user goes to CFR when the organisation is already migrated (never changes this result).
                        await cfrSyncService.SyncSavedUserAsync(userContext.ParishId, saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveUserFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name, the phone and the role of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: UserController.UpdateUser() -> UserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync().
        /// Validation Details: UserBaseDTOValidator ran before the action; the request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully."; NotFound for a user who is not staff of the organisation; Forbidden for a member whose
        /// account belongs to another organisation; UnprocessableEntity for a value the column cannot store or a role that is not one of the organisation; Conflict when the caller
        /// changes his own role or the last Event Manager would lose the role.
        /// Repository Interaction: Calls IUserRepository.UpdateUserAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The name, the phone and the role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateUserAsync(int id, UserBaseDTO input)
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
                else if (id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.UserIdInvalid;
                }
                else
                {
                    var saved = await repository.UpdateUserAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)saved.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.OtherOrganization => (ErrorCodes.Forbidden, EventMessages.UserOtherOrganization),
                        UserSaveStatus.ValueRejected => (ErrorCodes.UnprocessableEntity, EventMessages.UserValueRejected),
                        UserSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.UserRoleInvalid),
                        UserSaveStatus.OwnRoleChange => (ErrorCodes.Conflict, EventMessages.UserOwnRoleChange),
                        UserSaveStatus.LastManager => (ErrorCodes.Conflict, EventMessages.UserLastManagerRole),
                        UserSaveStatus.EmailExists or UserSaveStatus.EmailRemoved or UserSaveStatus.CannotDeleteSelf => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((UserSaveStatus)saved.Result == UserSaveStatus.Done)
                    {
                        // The edited staff user is updated in CFR when the organisation is already migrated (never changes this result).
                        await cfrSyncService.SyncSavedUserAsync(userContext.ParishId, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateUserFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the password of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: UserController.SetUserPassword() -> UserService.SetUserPasswordAsync() -> IUserRepository.SetUserPasswordAsync().
        /// Validation Details: UserPasswordDTOValidator ran before the action; the request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Maps the procedure outcome: Success with "Password Changed Successfully."; NotFound for a user who is not staff of the organisation; Forbidden for a member
        /// of another organisation; UnprocessableEntity for an empty password. The password is never logged: the log line holds the identifiers only.
        /// Repository Interaction: Calls IUserRepository.SetUserPasswordAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetUserPasswordAsync(int id, UserPasswordDTO input)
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
                else if (id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.UserIdInvalid;
                }
                else
                {
                    var saved = await repository.SetUserPasswordAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)saved.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, EventMessages.PasswordChanged),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.OtherOrganization => (ErrorCodes.Forbidden, EventMessages.UserOtherOrganization),
                        UserSaveStatus.ValueRejected => (ErrorCodes.UnprocessableEntity, EventMessages.UserPasswordRequired),
                        UserSaveStatus.EmailExists or UserSaveStatus.EmailRemoved or UserSaveStatus.CannotDeleteSelf or UserSaveStatus.LastManager or UserSaveStatus.RoleInvalid or UserSaveStatus.OwnRoleChange => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SetUserPasswordFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a user.
        /// Request Flow: UserController.DeleteUser() -> UserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully."; NotFound for a user who is not staff of the organisation; Forbidden for a member of another
        /// organisation; Conflict when the caller deletes himself or the user is the last Event Manager of the organisation.
        /// Repository Interaction: Calls IUserRepository.DeleteUserAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteUserAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = EventMessages.UserIdInvalid;
                }
                else
                {
                    var deleted = await repository.DeleteUserAsync(id);
                    (result.StatusCode, result.StatusMessage) = (UserSaveStatus)deleted.Result switch
                    {
                        UserSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        UserSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        UserSaveStatus.OtherOrganization => (ErrorCodes.Forbidden, EventMessages.UserOtherOrganization),
                        UserSaveStatus.CannotDeleteSelf => (ErrorCodes.Conflict, EventMessages.UserCannotDeleteSelf),
                        UserSaveStatus.LastManager => (ErrorCodes.Conflict, EventMessages.UserLastManager),
                        UserSaveStatus.EmailExists or UserSaveStatus.EmailRemoved or UserSaveStatus.ValueRejected or UserSaveStatus.RoleInvalid or UserSaveStatus.OwnRoleChange => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteUserFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
