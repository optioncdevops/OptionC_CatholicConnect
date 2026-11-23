namespace CatholicConnect.Congregation.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IReportService for the Congregation microservice (Congregation portal, Religious Congregations RC9).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the portal reports; the scope (congregation, province, house) is the token's, read by the repository from UserContextData.
    /// </summary>
    public class ReportService(ICongregationReportRepository repository, UserContextData userContext, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report in the token's scope (one row per diocese where the congregation is present).
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the portal.
        /// Request Flow: ReportController.GetSummary() -> ReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Validation Details: ReportSummaryQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSummaryListAsync(ReportSummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetPortalSummaryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetReportSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members away now or overdue in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the portal.
        /// Request Flow: ReportController.GetAwayMembers() -> ReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Validation Details: ReportAwayQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAwayMemberListAsync(ReportAwayQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetPortalAwayMemberListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetReportAwayMembersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the temporary assignments ending or overdue in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the portal.
        /// Request Flow: ReportController.GetAssignmentsEnding() -> ReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Validation Details: ReportAssignmentEndingQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAssignmentEndingListAsync(ReportAssignmentEndingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetPortalAssignmentEndingListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetReportAssignmentsEndingFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
