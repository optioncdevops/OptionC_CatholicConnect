namespace CatholicConnect.Report.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IReportService for the Report microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the report data: the signed-in user, the right (read from the database by the procedure, never from
    ///   the token or the request), the row limit and the logging.
    /// </summary>
    /// <param name="repository">The report data repository.</param>
    /// <param name="userContext">The signed-in user of the request, built from the validated token.</param>
    /// <param name="logger">The logger of this service.</param>
    public class ReportService(IReportRepository repository, UserContextData userContext, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the rows of the Diocese List report.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the printed Diocese List (the Parish Acutis "Diocese Details" list on paper).
        /// Request Flow: ReportStorage.AfterGetDataAsync() -> ReportService.GetDioceseListReportAsync() -> IReportRepository.GetDioceseListReportAsync().
        /// Validation Details: DioceseListReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only an Acutis user may print it: a token that carries a diocese, parish or organization scope is refused, and the
        /// role must hold Read Only or Read/Write on the Acutis "Diocese" feature (read fresh from the database, never from the token) before
        /// any row is read. A list longer than ReportLimits.MaxRows is refused with a message, never cut silently.
        /// Repository Interaction: Calls IReportRepository.GetAcutisAccessRightAsync(AcutisFeature.Diocese), then IReportRepository.GetDioceseListReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; Forbidden (logged); UnprocessableEntity with
        /// ReportMessages.TooManyRows; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, status and sort of the report.</param>
        /// <returns>ResultArgs holding a List of DioceseListReportResult on success.</returns>
        public async Task<ResultArgs> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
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
                else if (userContext.DioceseId > 0 || userContext.ParishId > 0 || userContext.OrganizationId > 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.DioceseListReportDenied, userContext.UserId, userContext.RoleId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else if (await repository.GetAcutisAccessRightAsync(AcutisFeature.Diocese) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.DioceseListReportDenied, userContext.UserId, userContext.RoleId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var data = await repository.GetDioceseListReportAsync(query);
                    if (data.TotalCount > ReportLimits.MaxRows)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = string.Format(CultureInfo.InvariantCulture, ReportMessages.TooManyRows, ReportLimits.MaxRows);
                    }
                    else
                    {
                        result.ResultData = data.Rows;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetDioceseListReportFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
