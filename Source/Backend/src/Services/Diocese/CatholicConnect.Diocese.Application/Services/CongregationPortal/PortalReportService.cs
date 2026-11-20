namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalReportService for the Diocese microservice (Congregation portal, Religious Congregations RC9).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the portal reports; the scope (congregation, province, house) is the token's, read by the repository from UserContextData.
    /// </summary>
    public class PortalReportService(ICongregationReportRepository repository, UserContextData userContext, ILogger<PortalReportService> logger): IPortalReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report in the token's scope (one row per diocese where the congregation is present).
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the portal.
        /// Request Flow: PortalReportController.GetSummary() -> PortalReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Validation Details: PortalSummaryQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSummaryListAsync(PortalSummaryQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetReportSummaryFailed, userContext.UserId);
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
        /// Request Flow: PortalReportController.GetAwayMembers() -> PortalReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Validation Details: PortalAwayQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAwayMemberListAsync(PortalAwayQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetReportAwayMembersFailed, userContext.UserId);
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
        /// Request Flow: PortalReportController.GetAssignmentsEnding() -> PortalReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Validation Details: PortalAssignmentEndingQueryDTOValidator ran before the action; the request must carry a congregation account (CongregationAccessFilter checked it fresh).
        /// Business Logic: A Provincial sees the congregation or the province, a Local Superior the house and its residents; the repository reads the scope from the token.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAssignmentEndingListAsync(PortalAssignmentEndingQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetReportAssignmentsEndingFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
