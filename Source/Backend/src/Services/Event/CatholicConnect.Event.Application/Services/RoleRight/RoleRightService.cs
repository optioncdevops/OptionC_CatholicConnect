namespace CatholicConnect.Event.Application.Services.RoleRight
{
    /// <summary>
    /// Business-logic implementation of IRoleRightService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Role Rights page, guards the signed-in role against locking itself out, maps the procedure outcomes to catalog messages and explicit status codes, and logs failures.
    /// </summary>
    public class RoleRightService(IRoleRightRepository repository, UserContextData userContext, ILogger<RoleRightService> logger): IRoleRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles whose page rights can be edited.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role picker of the Role Rights page.
        /// Request Flow: RoleRightController.GetRoleRightRoles() -> RoleRightService.GetRoleRightRolesAsync() -> IRoleRightRepository.GetRoleRightRolesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IRoleRightRepository.GetRoleRightRolesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRoleRightRolesAsync()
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
                    result.ResultData = await repository.GetRoleRightRolesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRoleRightRolesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns every page with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Rights page.
        /// Request Flow: RoleRightController.GetRoleRights() -> RoleRightService.GetRoleRightsAsync() -> IRoleRightRepository.GetRoleRightsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A role that cannot be edited gives no rows and answers NotFound with "No record found.".
        /// Repository Interaction: Calls IRoleRightRepository.GetRoleRightsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the pages; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>ResultArgs containing the pages.</returns>
        public async Task<ResultArgs> GetRoleRightsAsync(RoleRightQueryDTO query)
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
                    var rows = await repository.GetRoleRightsAsync(query);
                    result.StatusCode = rows.Count == 0 ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = rows.Count == 0 ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = rows;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRoleRightsFailed, query.RoleId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the page rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Role Rights page.
        /// Request Flow: RoleRightController.UpdateRoleRights() -> RoleRightService.UpdateRoleRightsAsync() -> IRoleRightRepository.UpdateRoleRightsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: When the role is the signed-in user's own and the list lowers the Role Rights page below Read/Write the save is refused (Forbidden, RoleRightOwnAccess) before any data is touched. The procedure outcome is then mapped: Done to "Updated successfully.", RoleNotFound to NotFound, PageNotFound to UnprocessableEntity.
        /// Repository Interaction: Calls IRoleRightRepository.UpdateRoleRightsAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role and its page rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateRoleRightsAsync(RoleRightDTO input)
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
                else if (input.RoleId == userContext.RoleId && input.Rights.Any(right => right.FeatureId == (int)EventFeature.RoleRights && right.AccessRight != (int)AccessRight.ReadWrite))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.RoleRightOwnAccess;
                }
                else
                {
                    var saved = await repository.UpdateRoleRightsAsync(input);
                    (result.StatusCode, result.StatusMessage) = (RoleRightSaveStatus)saved.Result switch
                    {
                        RoleRightSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        RoleRightSaveStatus.RoleNotFound => (ErrorCodes.NotFound, EventMessages.RoleRightRoleNotFound),
                        RoleRightSaveStatus.PageNotFound => (ErrorCodes.UnprocessableEntity, EventMessages.RoleRightPageNotFound),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateRoleRightsFailed, input.RoleId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
