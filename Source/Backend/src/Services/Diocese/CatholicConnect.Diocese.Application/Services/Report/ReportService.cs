namespace CatholicConnect.Diocese.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IReportService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the report pages and logs failures; the reports are read only, so there are no business rules beyond the signed-in user and the validated query.
    /// </summary>
    public class ReportService(IReportRepository repository, UserContextData userContext, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryParishes() -> ReportService.GetDirectoryParishListAsync() -> IReportRepository.GetDirectoryParishListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetDirectoryParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDirectoryParishListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetDirectoryParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDirectoryParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the mission parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parishes tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryMissionParishes() -> ReportService.GetDirectoryMissionParishListAsync() -> IReportRepository.GetDirectoryMissionParishListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetDirectoryMissionParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDirectoryMissionParishListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetDirectoryMissionParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDirectoryMissionParishesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active associations of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryAssociations() -> ReportService.GetDirectoryAssociationListAsync() -> IReportRepository.GetDirectoryAssociationListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetDirectoryAssociationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDirectoryAssociationListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetDirectoryAssociationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDirectoryAssociationsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active communities of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Communities tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryCommunities() -> ReportService.GetDirectoryCommunityListAsync() -> IReportRepository.GetDirectoryCommunityListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetDirectoryCommunityListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDirectoryCommunityListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetDirectoryCommunityListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDirectoryCommunitiesFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the institutes of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutes tab of the Institute report.
        /// Request Flow: ReportController.GetInstituteReport() -> ReportService.GetInstituteReportListAsync() -> IReportRepository.GetInstituteReportListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetInstituteReportListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstituteReportListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetInstituteReportListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetInstituteReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the institute members of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab of the Institute report.
        /// Request Flow: ReportController.GetInstituteMemberReport() -> ReportService.GetInstituteMemberReportListAsync() -> IReportRepository.GetInstituteMemberReportListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetInstituteMemberReportListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query)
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
                    result.ResultData = await repository.GetInstituteMemberReportListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetInstituteMemberReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the institutions of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions tab of the Institute report.
        /// Request Flow: ReportController.GetInstitutionReport() -> ReportService.GetInstitutionReportListAsync() -> IReportRepository.GetInstitutionReportListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetInstitutionReportListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetInstitutionReportListAsync(ReportQueryDTO query)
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
                    result.ResultData = await repository.GetInstitutionReportListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetInstitutionReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the postings of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor Transfer report.
        /// Request Flow: ReportController.GetPastorTransferReport() -> ReportService.GetPastorTransferReportListAsync() -> IReportRepository.GetPastorTransferReportListAsync().
        /// Validation Details: The query validator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check; the diocese is the token's and the search, sort and filters are the procedure's.
        /// Repository Interaction: Calls IReportRepository.GetPastorTransferReportListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query)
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
                    result.ResultData = await repository.GetPastorTransferReportListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetPastorTransferReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parishes of the Parish filter of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish filter of the Pastor Transfer report.
        /// Request Flow: ReportController.GetPastorTransferReportOptions() -> ReportService.GetPastorTransferReportOptionsAsync() -> IReportRepository.GetPastorTransferReportOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the bounded list is returned whole.
        /// Repository Interaction: Calls IReportRepository.GetPastorTransferReportOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the parishes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the parish options.</returns>
        public async Task<ResultArgs> GetPastorTransferReportOptionsAsync()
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
                    result.ResultData = await repository.GetPastorTransferReportOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetPastorTransferReportOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
