namespace CatholicConnect.Seminary.Application.Services.Seminarian
{
    /// <summary>
    /// Business-logic implementation of ISeminarianService for the Seminary microservice (Seminarians).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, reads the papers from Doc_BasePath (Seminary/Application/Documents/{SeminaryId}), maps the procedure outcomes to catalog messages with explicit status codes
    ///   (SeminarianStatusMap) and logs failures.
    /// </summary>
    public class SeminarianService(ISeminarianRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SeminarianService> logger): ISeminarianService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminarians the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminarians list.
        /// Request Flow: SeminarianController.GetSeminarians() -> SeminarianService.GetListAsync() -> ISeminarianRepository.GetListAsync().
        /// Validation Details: SeminarianQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given; who sees whom is decided in SQL Server.
        /// Repository Interaction: Calls ISeminarianRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(SeminarianQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SeminariansFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the profile of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The profile page.
        /// Request Flow: SeminarianController.GetSeminarian() -> SeminarianService.GetByIdAsync() -> ISeminarianRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Null answers NotFound; Access 0 answers Forbidden "Access Denied. This Seminarian Is Not One Of Yours." (the refusal was audited in SQL Server).
        /// Repository Interaction: Calls ISeminarianRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SeminarianDetailResult; Forbidden; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <returns>ResultArgs containing the profile.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var detail = await repository.GetByIdAsync(id);
                if (detail is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (detail.Profile.Access == SeminarianLimits.AccessNone)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = SeminaryMessages.SeminarianNotYours;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SeminariansFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Seminarians pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the Change Status form.
        /// Request Flow: SeminarianController.GetSeminarianLookups() -> SeminarianService.GetLookupsAsync() -> ISeminarianRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls ISeminarianRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SeminarianLookupsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetLookupsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetLookupsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SeminariansFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one paper of a seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download from the profile.
        /// Request Flow: SeminarianController.GetSeminarianDocument() -> SeminarianService.GetDocumentAsync() -> ISeminarianRepository.GetDocumentAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: The access check runs in SQL Server; the file is read from Seminary/Application/Documents/{SeminaryId} under the stored name of the row; a row whose file is missing is logged and answers
        /// NotFound.
        /// Repository Interaction: Calls ISeminarianRepository.GetDocumentAsync().
        /// Response Details: Success with a FileDownloadResult; Forbidden "This Paper Needs The Confidential Documents Right."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetDocumentAsync(int seminarianId, int documentId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var file = await repository.GetDocumentAsync(seminarianId, documentId);
                byte[]? content = file.Result > 0 && file.StoredFileName is not null ? await fileHandler.GetFileAsync(AdmissionStatusMap.DocumentDirectory(userContext.SeminaryId), file.StoredFileName) : null;
                if (file.Result > 0 && content is null)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.DocumentFileMissing, file.StoredFileName, documentId);
                }

                if (content is null)
                {
                    (result.StatusCode, result.StatusMessage) = SeminarianStatusMap.Describe(file.Result > 0 ? AdmissionLimits.ResultNotFound : file.Result, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType ?? FileSignature.PdfContentType, FileName = file.OriginalFileName ?? file.StoredFileName ?? string.Empty };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SeminariansFailed, nameof(GetDocumentAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Records a change of status.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Status (Formation Decisions group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: SeminarianController.ChangeSeminarianStatus() -> SeminarianService.ChangeStatusAsync() -> ISeminarianRepository.ChangeStatusAsync().
        /// Validation Details: ChangeStatusDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the change; -6, -12, -13, -14 and -15 are refusals.
        /// Repository Interaction: Calls ISeminarianRepository.ChangeStatusAsync().
        /// Response Details: Success with "Status Changed Successfully. Sponsor Notified."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The change.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeStatusAsync(ChangeStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.ChangeStatusAsync(input);
                (result.StatusCode, result.StatusMessage) = SeminarianStatusMap.Describe(outcome, ErrorCodes.Success, SeminaryMessages.StatusChanged);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SeminariansFailed, nameof(ChangeStatusAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
