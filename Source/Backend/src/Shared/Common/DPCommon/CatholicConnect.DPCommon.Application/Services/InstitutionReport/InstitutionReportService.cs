namespace CatholicConnect.DPCommon.Application.Services.InstitutionReport
{
    /// <summary>
    /// Business-logic implementation of IInstitutionReportService for the DPCommon library (Institutions phase IN4: the Institutions report and dashboard card of the Diocese,
    /// Parish and Congregation portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers, refuses a request without a user of a diocese or a congregation, and logs failures; the scope comes from the token, never from the query.
    /// - The filter lists reuse the options of the institution register (IInstitutionRepository.GetOptionsAsync, the same scope rule), so a report reader needs no right on the
    ///   Institutions page.
    /// </summary>
    public class InstitutionReportService(IInstitutionReportRepository repository, IInstitutionRepository institutionRepository, UserContextData userContext, ILogger<InstitutionReportService> logger): IInstitutionReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Institutions report in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions report page (server-side paging, search, sort, filters and the export of the whole filtered list page by page).
        /// Request Flow: InstitutionReportController.GetInstitutionReport() -> InstitutionReportService.GetReportAsync() -> IInstitutionReportRepository.GetReportAsync().
        /// Validation Details: InstitutionReportQueryDTOValidator ran before the action; the request must carry a user of a diocese or a congregation.
        /// Business Logic: Passes the query on as given; the procedure applies the scope of the token.
        /// Repository Interaction: Calls IInstitutionReportRepository.GetReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReportAsync(InstitutionReportQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionReportFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the counts of the Institutions card of the dashboard in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions card of the Diocese, Parish and Congregation dashboards.
        /// Request Flow: InstitutionReportController.GetInstitutionReportSummary() -> InstitutionReportService.GetSummaryAsync() -> IInstitutionReportRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user of a diocese or a congregation.
        /// Business Logic: The whole scope of the token, no filter.
        /// Repository Interaction: Calls IInstitutionReportRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionReportSummaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the filter lists of the Institutions report in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type and Located In Parish filters of the Institutions report.
        /// Request Flow: InstitutionReportController.GetInstitutionReportOptions() -> InstitutionReportService.GetOptionsAsync() -> IInstitutionRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese or a congregation.
        /// Business Logic: Keeps only the types and the parishes of the register options (dbo.usp_Institution_Manage action 6, the same scope rule).
        /// Repository Interaction: Calls IInstitutionRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    var options = await institutionRepository.GetOptionsAsync();
                    result.ResultData = new InstitutionReportOptionsResult { Types = options.Types, Parishes = options.Parishes };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetInstitutionReportOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
