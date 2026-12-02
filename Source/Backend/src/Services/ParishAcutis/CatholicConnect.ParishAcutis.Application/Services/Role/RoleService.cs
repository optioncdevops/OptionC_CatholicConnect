namespace CatholicConnect.ParishAcutis.Application.Services.Role
{
    /// <summary>
    /// Business-logic implementation of IRoleService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Role Details page, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class RoleService(IRoleRepository repository, UserContextData userContext, ILogger<RoleService> logger): IRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Details page (server-side paging, search and sort).
        /// Request Flow: RoleController.GetRoleList() -> RoleService.GetRoleListAsync() -> IRoleRepository.GetRoleListAsync().
        /// Validation Details: RoleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits).
        /// Repository Interaction: Calls IRoleRepository.GetRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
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
                AppLogger.LogError(logger, ex, RoleLogMessages.GetRolesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one role for the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Role form.
        /// Request Flow: RoleController.GetRoleById() -> RoleService.GetRoleByIdAsync() -> IRoleRepository.GetRoleByIdAsync().
        /// Validation Details: RoleKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role that does not exist or is deleted answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IRoleRepository.GetRoleByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The role identifier.</param>
        /// <returns>ResultArgs containing the role.</returns>
        public async Task<ResultArgs> GetRoleByIdAsync(RoleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var row = await repository.GetRoleByIdAsync(key);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, RoleLogMessages.GetRoleByIdFailed, key.Id);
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
        /// Purpose: Save the Add Role form.
        /// Request Flow: RoleController.SaveRole() -> RoleService.AddRoleAsync() -> IRoleRepository.AddRoleAsync().
        /// Validation Details: RoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", or Conflict with "A Role With This Name Already Exists.".
        /// Repository Interaction: Calls IRoleRepository.AddRoleAsync().
        /// Response Details: Created; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role name.</param>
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
                        RoleSaveStatus.NameExists => (ErrorCodes.Conflict, RoleMessages.NameExists),
                        RoleSaveStatus.SystemRole or RoleSaveStatus.InUse or RoleSaveStatus.NotFound or RoleSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, RoleLogMessages.SaveRoleFailed, userContext.UserId);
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
        /// Purpose: Save the Edit Role form.
        /// Request Flow: RoleController.UpdateRole() -> RoleService.UpdateRoleAsync() -> IRoleRepository.UpdateRoleAsync().
        /// Validation Details: RoleUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Forbidden for a system role, Conflict for a duplicate name.
        /// Repository Interaction: Calls IRoleRepository.UpdateRoleAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateRoleAsync(RoleUpdateDTO input)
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
                    var saved = await repository.UpdateRoleAsync(input);
                    (result.StatusCode, result.StatusMessage) = (RoleSaveStatus)saved.Result switch
                    {
                        RoleSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        RoleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        RoleSaveStatus.NameExists => (ErrorCodes.Conflict, RoleMessages.NameExists),
                        RoleSaveStatus.SystemRole => (ErrorCodes.Forbidden, RoleMessages.SystemRoleReadOnly),
                        RoleSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, RoleLogMessages.UpdateRoleFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role that no account has.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: RoleController.DeleteRole() -> RoleService.DeleteRoleAsync() -> IRoleRepository.DeleteRoleAsync().
        /// Validation Details: RoleKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Forbidden for a system role, Conflict for a role that accounts have.
        /// Repository Interaction: Calls IRoleRepository.DeleteRoleAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteRoleAsync(RoleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var deleted = await repository.DeleteRoleAsync(key);
                    (result.StatusCode, result.StatusMessage) = (RoleSaveStatus)deleted.Result switch
                    {
                        RoleSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        RoleSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        RoleSaveStatus.SystemRole => (ErrorCodes.Forbidden, RoleMessages.SystemRoleReadOnly),
                        RoleSaveStatus.InUse => (ErrorCodes.Conflict, RoleMessages.InUse),
                        RoleSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, RoleLogMessages.DeleteRoleFailed, key.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
