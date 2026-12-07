namespace CatholicConnect.ParishAcutis.Application.Services.Dashboard
{
    /// <summary>
    /// Business-logic implementation of IDashboardService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the dashboard counts and logs failures.
    /// </summary>
    public class DashboardService(IDashboardRepository repository, UserContextData userContext, ILogger<DashboardService> logger): IDashboardService
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts of the dioceses and the parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard cards.
        /// Request Flow: DashboardController.GetDashboardSummary() -> DashboardService.GetDashboardSummaryAsync() -> IDashboardRepository.GetDashboardSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Counts only; no record, name or contact is returned.
        /// Repository Interaction: Calls IDashboardRepository.GetDashboardSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard counts.</returns>
        public async Task<ResultArgs> GetDashboardSummaryAsync()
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
                    result.ResultData = await repository.GetDashboardSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetDashboardSummaryFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
