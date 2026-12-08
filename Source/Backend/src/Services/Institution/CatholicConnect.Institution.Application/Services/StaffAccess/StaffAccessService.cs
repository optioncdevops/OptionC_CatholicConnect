namespace CatholicConnect.Institution.Application.Services.StaffAccess
{
    /// <summary>
    /// Business-logic implementation of IStaffAccessService for the Institution microservice (the Access tab, Institutions phase IN3 item IN3-6).
    /// Service Responsibility:
    /// - Reads and saves Institution.UserModuleAccess of a staff person's login through IStaffAccessRepository (script 731); Admin only. The rights are read on every request
    ///   by Institution.usp_ModuleRight_Manage (721), so FeatureAccessFilter and the menu follow the change without any other code.
    /// </summary>
    public class StaffAccessService(IStaffAccessRepository repository, UserContextData userContext, ILogger<StaffAccessService> logger): IStaffAccessService
    {
        #region GET Methods

        /// <summary>
        /// Returns the access of a staff person on every grantable feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The Access tab.
        /// Request Flow: StaffAccessController.GetStaffAccess() -> StaffAccessService.GetStaffAccessAsync() -> IStaffAccessRepository.GetStaffAccessAsync().
        /// Validation Details: StaffAccessQueryDTOValidator ran before the action; only the Institution Admin (checked again in SQL Server).
        /// Business Logic: A person without a login answers UnprocessableEntity; an Admin's access answers the features with PortalRole 1 (the page shows "every module").
        /// Repository Interaction: Calls IStaffAccessRepository.GetStaffAccessAsync().
        /// Response Details: Success with a StaffAccessResult; NotFound; Forbidden; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The staff row.</param>
        /// <returns>ResultArgs containing a StaffAccessResult.</returns>
        public async Task<ResultArgs> GetStaffAccessAsync(StaffAccessQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)InstitutionPortalRole.Admin)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = StaffMessages.AdminOnly;
                }
                else
                {
                    var access = await repository.GetStaffAccessAsync(query.StaffId);
                    (result.StatusCode, result.StatusMessage) = (StaffAccessOutcome)access.Result switch
                    {
                        StaffAccessOutcome.Done => (ErrorCodes.Success, access.PortalRole == (int)InstitutionPortalRole.Admin ? StaffMessages.PersonIsAdmin : ErrorMessages.DataRetrievedSuccessfully),
                        StaffAccessOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffAccessOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffAccessOutcome.NoLogin => (ErrorCodes.UnprocessableEntity, StaffMessages.NoLogin),
                        StaffAccessOutcome.PersonIsAdmin => (ErrorCodes.UnprocessableEntity, StaffMessages.PersonIsAdmin),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = access.Result == (int)StaffAccessOutcome.Done ? access : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.AccessFailed, query.StaffId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the access of a staff person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Access tab.
        /// Request Flow: StaffAccessController.SaveStaffAccess() -> StaffAccessService.SaveStaffAccessAsync() -> IStaffAccessRepository.SaveStaffAccessAsync().
        /// Validation Details: StaffAccessDTOValidator ran before the action; only the Institution Admin (checked again in SQL Server).
        /// Business Logic: Features that are not grantable are ignored in SQL Server; an Admin's access is not stored (every access).
        /// Repository Interaction: Calls IStaffAccessRepository.SaveStaffAccessAsync().
        /// Response Details: Success with "Saved Successfully."; NotFound; Forbidden; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff row and the access per feature.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveStaffAccessAsync(StaffAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)InstitutionPortalRole.Admin)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = StaffMessages.AdminOnly;
                }
                else
                {
                    int outcome = await repository.SaveStaffAccessAsync(input);
                    (result.StatusCode, result.StatusMessage) = (StaffAccessOutcome)outcome switch
                    {
                        StaffAccessOutcome.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        StaffAccessOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffAccessOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffAccessOutcome.NoLogin => (ErrorCodes.UnprocessableEntity, StaffMessages.NoLogin),
                        StaffAccessOutcome.PersonIsAdmin => (ErrorCodes.UnprocessableEntity, StaffMessages.PersonIsAdmin),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.AccessFailed, input.StaffId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
