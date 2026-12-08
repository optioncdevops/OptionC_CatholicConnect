namespace CatholicConnect.Institution.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Institution microservice (Institutions phase IN3 item IN3-7).
    /// Service Responsibility:
    /// - Reads the counts of the token's institution through IDashboardRepository (Institution.usp_Dashboard_Get, script 733) and owns the ResultArgs.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the token's institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Dashboard (current staff, staff who can sign in, documents and those expiring within 90 days, job roles).
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The token must carry an account and an institution; FeatureAccessFilter checked the Dashboard right.
        /// Business Logic: None besides the read.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with a DashboardResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a DashboardResult.</returns>
        public async Task<ResultArgs> GetDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetDashboardAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.DashboardFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
