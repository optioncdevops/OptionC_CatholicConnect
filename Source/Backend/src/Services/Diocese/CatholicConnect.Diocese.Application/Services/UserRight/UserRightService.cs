namespace CatholicConnect.Diocese.Application.Services.UserRight
{
    /// <summary>
    /// Business-logic implementation of IUserRightService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the User Rights screen, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   diocese and the creator and updater are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class UserRightService(IUserRightRepository repository, UserContextData userContext, ILogger<UserRightService> logger): IUserRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles the signed-in user's diocese can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: UserRightController.GetRightRoles() -> UserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync().
        /// Validation Details: The request must carry a user and a diocese (a token without a diocese answers UnAuthorized).
        /// Business Logic: A bounded list returned whole; the diocese comes from the token.
        /// Repository Interaction: Calls IUserRightRepository.GetRightRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRightRoleListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetRightRoleListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetRightRolesFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the feature tree of the Diocese menu with the effective access of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: UserRightController.GetRights() -> UserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync().
        /// Validation Details: UserRightScopeDTOValidator ran before the action; the request must carry a user and a diocese (a token without a diocese answers UnAuthorized).
        /// Business Logic: A role the diocese cannot edit answers UnprocessableEntity; a feature with no stored right is shown as Deny.
        /// Repository Interaction: Calls IUserRightRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the tree; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>ResultArgs containing the tree.</returns>
        public async Task<ResultArgs> GetRightsAsync(UserRightScopeDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var read = await repository.GetRightsAsync(query);
                    (result.StatusCode, result.StatusMessage) = (UserRightStatus)read.Result switch
                    {
                        UserRightStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                        UserRightStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, DioceseMessages.RightRoleInvalid),
                        UserRightStatus.InvalidFeature or UserRightStatus.InvalidAccess or UserRightStatus.OwnAccess or UserRightStatus.AdminFloor or UserRightStatus.SystemRole => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = read.Result == (int)UserRightStatus.Done ? new UserRightsResult { RoleId = query.RoleId, RoleName = read.RoleName ?? string.Empty, IsSystem = read.IsSystem, Features = read.Features } : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetRightsFailed, query.RoleId, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: UserRightController.SaveRights() -> UserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync().
        /// Validation Details: UserRightDTOValidator ran before the action; the request must carry a user and a diocese (a token without a diocese answers UnAuthorized).
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully." and the number of rights changed, UnprocessableEntity for a role, feature
        /// or access right that is not valid, Conflict when the save would take away the signed-in user's own User Rights access or lower the Admin role.
        /// Repository Interaction: Calls IUserRightRepository.SaveRightsAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role and the rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRightsAsync(UserRightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SaveRightsAsync(input);
                    (result.StatusCode, result.StatusMessage) = (UserRightStatus)saved.Result switch
                    {
                        UserRightStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        UserRightStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, DioceseMessages.RightRoleInvalid),
                        UserRightStatus.InvalidFeature => (ErrorCodes.UnprocessableEntity, DioceseMessages.RightFeatureInvalid),
                        UserRightStatus.InvalidAccess => (ErrorCodes.UnprocessableEntity, DioceseMessages.RightAccessInvalid),
                        UserRightStatus.OwnAccess => (ErrorCodes.Conflict, DioceseMessages.RightOwnAccess),
                        UserRightStatus.AdminFloor => (ErrorCodes.Conflict, DioceseMessages.RightAdminFloor),
                        UserRightStatus.SystemRole => (ErrorCodes.Forbidden, DioceseMessages.RightSystemRole),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)UserRightStatus.Done ? saved.Changed : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveRightsFailed, input.RoleId, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
