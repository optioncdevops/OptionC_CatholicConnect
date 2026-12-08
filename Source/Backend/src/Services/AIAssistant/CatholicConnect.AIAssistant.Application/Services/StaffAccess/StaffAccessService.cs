namespace CatholicConnect.AIAssistant.Application.Services.StaffAccess
{
    /// <summary>
    /// Business-logic implementation of IStaffAccessService for the AIAssistant microservice.
    /// Service Responsibility:
    /// - Turns the right read by AIAssistant.usp_StaffAccess_Check into a ResultArgs and logs refusals and failures.
    /// </summary>
    public class StaffAccessService(IStaffAccessRepository repository, UserContextData userContext, ILogger<StaffAccessService> logger): IStaffAccessService
    {
        #region GET Methods

        /// <summary>
        /// Checks the right of the signed-in Acutis staff user to one AI Integration page.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the Acutis menu rights on the server, read fresh from the database on every request.
        /// Request Flow: StaffAccessFilter -> StaffAccessService.CheckStaffAccessAsync() -> IStaffAccessRepository.GetStaffAccessRightAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read/Write allows everything; Read Only allows an action that does not change data; no right (or an unknown, inactive or locked account) refuses (logged as a warning).
        /// Repository Interaction: Calls IStaffAccessRepository.GetStaffAccessRightAsync().
        /// Response Details: Success; UnAuthorized; Forbidden with "You do not have permission to perform this action."; InternalServerError (logged).
        /// </remarks>
        /// <param name="feature">The page of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run.</returns>
        public async Task<ResultArgs> CheckStaffAccessAsync(AIAssistantFeature feature, bool requiresWrite)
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
                    var right = (AccessRight)await repository.GetStaffAccessRightAsync((int)feature);
                    bool allowed = right == AccessRight.ReadWrite || (!requiresWrite && right == AccessRight.ReadOnly);
                    if (allowed)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, AIAssistantLogMessages.AccessDenied, userContext.UserId, (int)feature, requiresWrite);
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ErrorMessages.Forbidden;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIAssistantLogMessages.AccessCheckFailed, userContext.UserId, (int)feature);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
