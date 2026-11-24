namespace CatholicConnect.Diocese.Application.Services.CongregationReport
{
    /// <summary>
    /// Business-logic implementation of ICongregationReportService for the Diocese microservice (Religious Congregations RC9).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Congregation Report and logs failures; the reports are read only, so there are no business rules beyond the signed-in user and the
    ///   validated query (the diocese is the token's, read by the repository).
    /// </summary>
    public class CongregationReportService(ICongregationReportRepository repository, UserContextData userContext, ILogger<CongregationReportService> logger): ICongregationReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report (one row per congregation present in the diocese).
        /// </summary>
        /// <remarks>
        /// Purpose: The Summary tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetSummary() -> CongregationReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetSummaryListAsync().
        /// Validation Details: CongregationSummaryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the filters, search and sort are the procedure's.
        /// Repository Interaction: Calls ICongregationReportRepository.GetSummaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSummaryListAsync(CongregationSummaryQueryDTO query)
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
                    result.ResultData = await repository.GetSummaryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCongregationSummaryFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away &amp; Overdue tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetAwayMembers() -> CongregationReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetAwayMemberListAsync().
        /// Validation Details: CongregationAwayQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the filters, search and sort are the procedure's.
        /// Repository Interaction: Calls ICongregationReportRepository.GetAwayMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAwayMemberListAsync(CongregationAwayQueryDTO query)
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
                    result.ResultData = await repository.GetAwayMemberListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCongregationAwayMembersFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the temporary assignments ending within the window or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments Ending tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetAssignmentsEnding() -> CongregationReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetAssignmentEndingListAsync().
        /// Validation Details: CongregationAssignmentEndingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the filters, search and sort are the procedure's.
        /// Repository Interaction: Calls ICongregationReportRepository.GetAssignmentEndingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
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
                    result.ResultData = await repository.GetAssignmentEndingListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCongregationAssignmentsEndingFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the houses of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetHouses() -> CongregationReportService.GetHouseListAsync() -> ICongregationReportRepository.GetHouseListAsync().
        /// Validation Details: CongregationPlaceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the filters, search and sort are the procedure's.
        /// Repository Interaction: Calls ICongregationReportRepository.GetHouseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetHouseListAsync(CongregationPlaceQueryDTO query)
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
                    result.ResultData = await repository.GetHouseListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCongregationHousesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the works of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetWorks() -> CongregationReportService.GetWorkListAsync() -> ICongregationReportRepository.GetWorkListAsync().
        /// Validation Details: CongregationPlaceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the filters, search and sort are the procedure's.
        /// Repository Interaction: Calls ICongregationReportRepository.GetWorkListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetWorkListAsync(CongregationPlaceQueryDTO query)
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
                    result.ResultData = await repository.GetWorkListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCongregationWorksFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
