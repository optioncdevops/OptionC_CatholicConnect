namespace CatholicConnect.Seminary.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the Seminary microservice (Dashboard).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, reads the Dashboard with explicit status codes and catalog messages and logs failures.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Dashboard of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: DashboardController.GetDashboard() -> DashboardService.GetDashboardAsync() -> IDashboardRepository.GetDashboardAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only; which sections the caller sees is decided by his menu rights in the frontend.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a DashboardResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the Dashboard.</returns>
        public async Task<ResultArgs> GetDashboardAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetDashboardAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.DashboardFailed, nameof(GetDashboardAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
