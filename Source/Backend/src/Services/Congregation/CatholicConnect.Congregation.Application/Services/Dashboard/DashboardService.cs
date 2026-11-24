namespace CatholicConnect.Congregation.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Congregation microservice (Congregation portal).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the dashboard; the scope is the token's (the repository reads it from UserContextData).
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the portal.
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house; pending approvals are 0 until RC8.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a DashboardResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a DashboardResult.</returns>
        public async Task<ResultArgs> GetDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetDashboardFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
