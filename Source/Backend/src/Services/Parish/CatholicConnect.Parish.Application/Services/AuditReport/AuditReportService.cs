namespace CatholicConnect.Parish.Application.Services.AuditReport
{
    /// <summary>
    /// Business-logic implementation of IAuditReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the audit report and logs failures; the parish is the token's.
    /// </summary>
    public class AuditReportService(IAuditReportRepository repository, UserContextData userContext, ILogger<AuditReportService> logger): IAuditReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the parish per year.
        /// </summary>
        /// <remarks>
        /// Purpose: The Audit Report chart and table.
        /// Request Flow: AuditReportController.GetAuditReport() -> AuditReportService.GetYearlyAsync() -> IAuditReportRepository.GetYearlyAsync().
        /// Validation Details: AuditReportQueryDTOValidator ran before the action (the years and the category); the request must carry a user.
        /// Business Logic: Passes the query on as given; the families are counted by their registration date and the sacraments by their own date (P72).
        /// Repository Interaction: Calls IAuditReportRepository.GetYearlyAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and one row per year; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The years and the category.</param>
        /// <returns>ResultArgs containing one row per year.</returns>
        public async Task<ResultArgs> GetYearlyAsync(AuditReportQueryDTO query)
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
                    result.ResultData = await repository.GetYearlyAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAuditReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
