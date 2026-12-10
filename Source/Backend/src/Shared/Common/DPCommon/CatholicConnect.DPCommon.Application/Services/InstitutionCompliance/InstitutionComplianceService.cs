namespace CatholicConnect.DPCommon.Application.Services.InstitutionCompliance
{
    /// <summary>
    /// Business-logic implementation of IInstitutionComplianceService for the DPCommon library (Institutions phase IN5: the Safe Environment Compliance report of the Diocese,
    /// Parish and Congregation portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers, refuses a request without a user of a diocese or a congregation (as InstitutionReportService), and logs failures; the scope comes from
    ///   the token, never from the query. Counts only: no person's name or date leaves the institution.
    /// </summary>
    public class InstitutionComplianceService(IInstitutionComplianceRepository repository, UserContextData userContext, ILogger<InstitutionComplianceService> logger): IInstitutionComplianceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the report in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment Compliance report page (server-side paging, search, sort and filters).
        /// Request Flow: InstitutionComplianceController.GetInstitutionCompliance() -> InstitutionComplianceService.GetReportAsync() -> IInstitutionComplianceRepository.GetReportAsync().
        /// Validation Details: InstitutionComplianceQueryDTOValidator ran before the action; the request must carry a user of a diocese or a congregation.
        /// Business Logic: Passes the query on as given; the procedure applies the scope of the token.
        /// Repository Interaction: Calls IInstitutionComplianceRepository.GetReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReportAsync(InstitutionComplianceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionComplianceFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the totals of the signed-in user's whole scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals above the Safe Environment Compliance report.
        /// Request Flow: InstitutionComplianceController.GetInstitutionComplianceSummary() -> InstitutionComplianceService.GetSummaryAsync() -> IInstitutionComplianceRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user of a diocese or a congregation.
        /// Business Logic: The whole scope of the token, no filter.
        /// Repository Interaction: Calls IInstitutionComplianceRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the totals.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || (userContext.DioceseId <= 0 && userContext.CongregationId <= 0))
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionComplianceFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
