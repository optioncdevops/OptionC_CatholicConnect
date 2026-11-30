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
        /// Returns the row of the Baptism Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Baptism Certificate, opened from a row of the Parish "Baptism Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetBaptismCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetBaptismCertificateAsync().
        /// Validation Details: BaptismCertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Baptism Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the
        /// token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.BaptismReport), then IReportRepository.GetBaptismCertificateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one BaptismCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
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
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.BaptismReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.BaptismCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetBaptismCertificateAsync(query.Id);
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = new List<BaptismCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetBaptismCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the Confirmation Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Confirmation Certificate, opened from a row of the Parish "Confirmation Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetConfirmationCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetConfirmationCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Confirmation Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.ConfirmationReport), then IReportRepository.GetConfirmationCertificateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one ConfirmationCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query)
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
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.ConfirmationReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.ConfirmationCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetConfirmationCertificateAsync(query.Id);
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = new List<ConfirmationCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetConfirmationCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the First Holy Communion Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the First Holy Communion Certificate, opened from a row of the Parish "Holy Eucharist Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetHolyCommunionCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetHolyCommunionCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Holy Eucharist Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and the own family for a parishioner), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.EucharistReport), then IReportRepository.GetHolyCommunionCertificateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one HolyCommunionCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetHolyCommunionCertificateReportAsync(CertificateReportQueryDTO query)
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
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.EucharistReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.HolyCommunionCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetHolyCommunionCertificateAsync(query.Id);
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = new List<HolyCommunionCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetHolyCommunionCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the row of the Holy Matrimony Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The data of the Holy Matrimony Certificate, opened from a row of the Parish "Matrimony Report".
        /// Request Flow: ViewerLayoutStore.AfterGetDataAsync() -> ReportService.GetMatrimonyCertificateReportAsync() -> IReportRepository.GetParishAccessRightAsync() and
        /// IReportRepository.GetMatrimonyCertificateAsync().
        /// Validation Details: CertificateReportQueryDTOValidator ran in the report storage; the request must carry a user.
        /// Business Logic: Only a Parish user may print it: a token without a parish is refused, and the role must hold Read Only or Read/Write on the
        /// Parish "Matrimony Report" feature (read fresh from the database, never from the token) before the entry is read. The entry is read only in the token's parish (and, for a parishioner, only when the groom or the bride is of the own family), so an id of another parish answers NotFound.
        /// Repository Interaction: Calls IReportRepository.GetParishAccessRightAsync(ParishFeature.MatrimonyReport), then IReportRepository.GetMatrimonyCertificateAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a List of one row; UnAuthorized; Forbidden (logged); NotFound with
        /// ErrorMessages.NoRecordFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one MatrimonyCertificateReportResult on success.</returns>
        public async Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query)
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
                else if (userContext.ParishId <= 0 || await repository.GetParishAccessRightAsync(ParishFeature.MatrimonyReport) <= 0)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.MatrimonyCertificateReportDenied, userContext.UserId, userContext.RoleId, userContext.ParishId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var certificate = await repository.GetMatrimonyCertificateAsync(query.Id);
                    if (certificate is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = new List<MatrimonyCertificateReportResult> { certificate };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.GetMatrimonyCertificateReportFailed, query.Id, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
