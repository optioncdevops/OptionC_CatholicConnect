namespace CatholicConnect.Event.Application.Services.Role
{
    /// <summary>
    /// Business-logic implementation of IRoleService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Roles page, maps the typed procedure outcomes (RoleSaveStatus) to catalog messages and explicit status codes and logs failures;
    ///   the organisation and the caller are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class RoleService(IRoleRepository repository, UserContextData userContext, ILogger<RoleService> logger): IRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Roles list.
        /// Request Flow: RoleController.GetRoles() -> RoleService.GetRoleListAsync() -> IRoleRepository.GetRoleListAsync().
        /// Validation Details: RoleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given; an empty page is a normal answer.
        /// Repository Interaction: Calls IRoleRepository.GetRoleListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRoleListAsync(RoleQueryDTO query)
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
                    result.ResultData = await repository.GetRoleListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRolesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: RoleController.GetRoleById() -> RoleService.GetRoleByIdAsync() -> IRoleRepository.GetRoleByIdAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest with "Role is invalid.".
        /// Business Logic: A role that is not one of the organisation answers NotFound with "No record found.".
        /// Repository Interaction: Calls IRoleRepository.GetRoleByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the role; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs containing the role.</returns>
        public async Task<ResultArgs> GetRoleByIdAsync(int id)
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
                    result.StatusMessage = EventMessages.RoleIdInvalid;
                }
                else
                {
                    var role = await repository.GetRoleByIdAsync(id);
                    result.StatusCode = role is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = role is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = role;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRoleByIdFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns every role of the organisation for a pick list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role field of the user form.
        /// Request Flow: RoleController.GetRoleOptions() -> RoleService.GetRoleOptionsAsync() -> IRoleRepository.GetRoleOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IRoleRepository.GetRoleOptionsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRoleOptionsAsync()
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
                    result.ResultData = await repository.GetRoleOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRoleOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: RoleController.SaveRole() -> RoleService.AddRoleAsync() -> IRoleRepository.AddRoleAsync().
        /// Validation Details: RoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully."; Conflict for a name a role of the organisation already has; UnprocessableEntity
        /// for an empty name.
        /// Repository Interaction: Calls IRoleRepository.AddRoleAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddRoleAsync(RoleDTO input)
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
                    var saved = await repository.AddRoleAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (RoleSaveStatus)saved.Result switch
                    {
                        RoleSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.RoleNameExists),
                        RoleSaveStatus.ValueRejected => (ErrorCodes.UnprocessableEntity, EventMessages.RoleNameRequired),
                        RoleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        RoleSaveStatus.Done or RoleSaveStatus.BuiltIn or RoleSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveRoleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: RoleController.UpdateRole() -> RoleService.UpdateRoleAsync() -> IRoleRepository.UpdateRoleAsync().
        /// Validation Details: RoleDTOValidator ran before the action; the request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully."; NotFound for a role that is not one of the organisation; Forbidden for the built-in
        /// role; Conflict for a name already used; UnprocessableEntity for an empty name.
        /// Repository Interaction: Calls IRoleRepository.UpdateRoleAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateRoleAsync(int id, RoleDTO input)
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
                    result.StatusMessage = EventMessages.RoleIdInvalid;
                }
                else
                {
                    var saved = await repository.UpdateRoleAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (RoleSaveStatus)saved.Result switch
                    {
                        RoleSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        RoleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        RoleSaveStatus.BuiltIn => (ErrorCodes.Forbidden, EventMessages.RoleBuiltIn),
                        RoleSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.RoleNameExists),
                        RoleSaveStatus.ValueRejected => (ErrorCodes.UnprocessableEntity, EventMessages.RoleNameRequired),
                        RoleSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateRoleFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a role.
        /// Request Flow: RoleController.DeleteRole() -> RoleService.DeleteRoleAsync() -> IRoleRepository.DeleteRoleAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted successfully."; NotFound for a role that is not one of the organisation; Forbidden for the built-in
        /// role; Conflict while staff hold the role.
        /// Repository Interaction: Calls IRoleRepository.DeleteRoleAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteRoleAsync(int id)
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
                    result.StatusMessage = EventMessages.RoleIdInvalid;
                }
                else
                {
                    var deleted = await repository.DeleteRoleAsync(id);
                    (result.StatusCode, result.StatusMessage) = (RoleSaveStatus)deleted.Result switch
                    {
                        RoleSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        RoleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        RoleSaveStatus.BuiltIn => (ErrorCodes.Forbidden, EventMessages.RoleBuiltIn),
                        RoleSaveStatus.InUse => (ErrorCodes.Conflict, EventMessages.RoleInUse),
                        RoleSaveStatus.NameExists or RoleSaveStatus.ValueRejected => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteRoleFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
