namespace CatholicConnect.Seminary.Application.Services.Application
{
    /// <summary>
    /// Business-logic implementation of IApplicationService for the Seminary microservice (Admissions).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, stores and reads the papers under Doc_BasePath (Seminary/Application/Documents/{SeminaryId}), maps the procedure outcomes to catalog messages with
    ///   explicit status codes (AdmissionStatusMap) and logs failures.
    /// </summary>
    public class ApplicationService(IApplicationRepository repository, IFileHandlerService fileHandler, IFileLinkService fileLinks, UserContextData userContext, ILogger<ApplicationService> logger): IApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the applications of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admissions list.
        /// Request Flow: ApplicationController.GetApplications() -> ApplicationService.GetListAsync() -> IApplicationRepository.GetListAsync().
        /// Validation Details: ApplicationQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IApplicationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(ApplicationQueryDTO query)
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the number of applications of the entered seminary, in all and by status.
        /// </summary>
        /// <remarks>
        /// Purpose: The counts beside the tabs of the Admissions list.
        /// Request Flow: ApplicationController.GetApplicationCounts() -> ApplicationService.GetCountsAsync() -> IApplicationRepository.GetCountsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: None beyond the seminary scope.
        /// Repository Interaction: Calls IApplicationRepository.GetCountsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an ApplicationCountsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        public async Task<ResultArgs> GetCountsAsync()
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

                result.ResultData = await repository.GetCountsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetCountsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one application with its checklist and activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The application page.
        /// Request Flow: ApplicationController.GetApplication() -> ApplicationService.GetByIdAsync() -> IApplicationRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Another seminary's application answers NotFound.
        /// Repository Interaction: Calls IApplicationRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an ApplicationDetailResult; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The application.</param>
        /// <returns>ResultArgs containing the application.</returns>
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
                result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = detail;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Admissions forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The sponsor, Formator and year level choices.
        /// Request Flow: ApplicationController.GetApplicationLookups() -> ApplicationService.GetLookupsAsync() -> IApplicationRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IApplicationRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an ApplicationLookupsResult; UnAuthorized; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the seminarians and applications of any seminary that may be the same person.
        /// </summary>
        /// <remarks>
        /// Purpose: The duplicate check of the Add Paper Application form.
        /// Request Flow: ApplicationController.GetApplicationDuplicates() -> ApplicationService.GetDuplicatesAsync() -> IApplicationRepository.GetDuplicatesAsync().
        /// Validation Details: DuplicateQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A warning only; the Admin decides.
        /// Repository Interaction: Calls IApplicationRepository.GetDuplicatesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The name, date of birth and e-mail.</param>
        /// <returns>ResultArgs containing the rows.</returns>
        public async Task<ResultArgs> GetDuplicatesAsync(DuplicateQueryDTO query)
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

                result.ResultData = await repository.GetDuplicatesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetDuplicatesAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one document of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download.
        /// Request Flow: ApplicationController.GetApplicationDocument() -> ApplicationService.GetDocumentAsync() -> IApplicationRepository.GetDocumentAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: The access check (Confidential Documents right, audited) runs in SQL Server; the file is read from Seminary/Application/Documents/{SeminaryId} under the stored name of the row; a row whose
        /// file is missing is logged and answers NotFound.
        /// Repository Interaction: Calls IApplicationRepository.GetDocumentAsync().
        /// Response Details: Success with a FileDownloadResult (the content type found at upload, the client's file name); Forbidden "This Paper Needs The Confidential Documents Right.";
        /// NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetDocumentAsync(int documentId)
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

                var file = await repository.GetDocumentAsync(documentId);
                byte[]? content = file.Result > 0 && file.StoredFileName is not null ? await fileHandler.GetFileAsync(AdmissionStatusMap.DocumentDirectory(userContext.SeminaryId), file.StoredFileName) : null;
                if (file.Result > 0 && content is null)
                {
                    AppLogger.LogWarning(logger, null, SeminaryLogMessages.DocumentFileMissing, file.StoredFileName, documentId);
                }

                if (content is null)
                {
                    (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(file.Result > 0 ? AdmissionLimits.ResultNotFound : file.Result, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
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
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetDocumentAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a signed, short-lived link to one document of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Open a paper by URL in the browser (the eForm pattern of OptionC: the API answers the path, the frontend joins it to its document base URL).
        /// Request Flow: ApplicationController.GetApplicationDocumentLink() -> ApplicationService.GetDocumentLinkAsync() -> IApplicationRepository.GetDocumentAsync() and IFileLinkService.CreateLink().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: The access check (Confidential Documents right) and the audit row run in SQL Server exactly as for a download; only an allowed read gets a link, made for
        /// Seminary/Application/Documents/{SeminaryId}/{stored name} of the row (never a path from the request) and valid for FileLinkService.LifetimeMinutes.
        /// Repository Interaction: Calls IApplicationRepository.GetDocumentAsync().
        /// Response Details: Success with a DocumentLinkResult (relative path, token, expiry, file name, content type); Forbidden "This Paper Needs The Confidential Documents Right.";
        /// NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the link.</returns>
        public async Task<ResultArgs> GetDocumentLinkAsync(int documentId)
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

                var file = await repository.GetDocumentAsync(documentId);
                if (file.Result > 0 && file.StoredFileName is not null)
                {
                    var link = fileLinks.CreateLink(Path.Combine(AdmissionStatusMap.DocumentDirectory(userContext.SeminaryId), file.StoredFileName));
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = new DocumentLinkResult { RelativePath = link.RelativePath, Token = link.Token, ExpiresAt = link.ExpiresAt, FileName = file.OriginalFileName ?? file.StoredFileName, ContentType = file.ContentType ?? FileSignature.PdfContentType };
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(file.Result > 0 ? AdmissionLimits.ResultNotFound : file.Result, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(GetDocumentLinkAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a paper application.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Paper Application.
        /// Request Flow: ApplicationController.SaveApplication() -> ApplicationService.AddAsync() -> IApplicationRepository.AddAsync().
        /// Validation Details: ApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The number, the checklist rows and the audit row are made in SQL Server; a positive value is the new id.
        /// Repository Interaction: Calls IApplicationRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        public async Task<ResultArgs> AddAsync(ApplicationDTO input)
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

                int outcome = await repository.AddAsync(input);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(AddAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores a paper for one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: Attach a paper.
        /// Request Flow: ApplicationController.SaveApplicationDocument() -> ApplicationService.AttachDocumentAsync() -> IFileHandlerService.SaveFileAsAsync() and IApplicationRepository.AttachDocumentAsync().
        /// Validation Details: ApplicationDocumentDTOValidator ran before the action (file present, size); the caller must have entered a seminary; the type is found from the file's first
        /// bytes (FileSignature.DetectDocumentOrWebp: PDF, PNG, JPEG, WebP), never from its name or the content type the browser sent.
        /// Business Logic: The stored name is a new GUID with the extension of the type found, saved in Seminary/Application/Documents/{SeminaryId}; the client's file name is kept for display without any folder part;
        /// when the procedure refuses the row (not found, confidential without the right, closed) or anything fails, the stored file is removed again.
        /// Repository Interaction: Calls IApplicationRepository.AttachDocumentAsync().
        /// Response Details: Created with "Saved Successfully." and the document id; BadRequest "Select A File To Upload."; UnsupportedMediaType "Upload A PDF, JPG, PNG Or WebP File.";
        /// Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The checklist row and the file.</param>
        /// <returns>ResultArgs containing the document id.</returns>
        public async Task<ResultArgs> AttachDocumentAsync(ApplicationDocumentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            string directory = AdmissionStatusMap.DocumentDirectory(userContext.SeminaryId);
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 || userContext.SeminaryId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = result.StatusCode == ErrorCodes.UnAuthorized ? ErrorMessages.UnAuthorized : SeminaryMessages.FileRequired;
                    return result;
                }

                var type = await FileSignature.DetectDocumentOrWebpAsync(input.File);
                if (type is null)
                {
                    result.StatusCode = ErrorCodes.UnsupportedMediaType;
                    result.StatusMessage = SeminaryMessages.FileTypeInvalid;
                    return result;
                }

                storedName = $"{Guid.NewGuid():N}{type.Value.Extension}";
                await fileHandler.SaveFileAsAsync(input.File, directory, storedName);
                var record = new ApplicationDocumentRecordDTO
                {
                    ItemId = input.ItemId,
                    ExpiresOn = input.ExpiresOn,
                    StoredFileName = storedName,
                    OriginalFileName = Path.GetFileName(input.File.FileName),
                    ContentType = type.Value.ContentType,
                    FileSize = input.File.Length,
                };
                int outcome = await repository.AttachDocumentAsync(record);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                result.ResultData = outcome > 0 ? outcome : null;
                keep = outcome > 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(AttachDocumentAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (storedName is not null && !keep)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(directory, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, SeminaryLogMessages.DocumentCleanupFailed, storedName);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of an open application.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Application.
        /// Request Flow: ApplicationController.UpdateApplication() -> ApplicationService.UpdateAsync() -> IApplicationRepository.UpdateAsync().
        /// Validation Details: ApplicationUpdateDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Only an application of the caller's seminary that is still open (New, Missing Items or Ready) changes; -6, -10 and -12 are refusals.
        /// Repository Interaction: Calls IApplicationRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully." and the id; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and its new details.</param>
        /// <returns>ResultArgs containing the application id.</returns>
        public async Task<ResultArgs> UpdateAsync(ApplicationUpdateDTO input)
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

                int outcome = await repository.UpdateAsync(input);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
                result.ResultData = outcome > 0 ? input.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(UpdateAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the status, note and expiry of one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: The checklist.
        /// Request Flow: ApplicationController.UpdateChecklistItem() -> ApplicationService.UpdateItemAsync() -> IApplicationRepository.UpdateItemAsync().
        /// Validation Details: ChecklistItemDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive value is the new application status (2 Missing Items, 3 Ready); -6, -9 and -10 are refusals.
        /// Repository Interaction: Calls IApplicationRepository.UpdateItemAsync().
        /// Response Details: Success with "Updated Successfully." and the new status; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The row and its values.</param>
        /// <returns>ResultArgs containing the new application status.</returns>
        public async Task<ResultArgs> UpdateItemAsync(ChecklistItemDTO input)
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

                int outcome = await repository.UpdateItemAsync(input);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(UpdateItemAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Accepts a Ready application.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept (Formation Decisions group, checked by FeatureAccessFilter).
        /// Request Flow: ApplicationController.AcceptApplication() -> ApplicationService.AcceptAsync() -> IApplicationRepository.AcceptAsync().
        /// Validation Details: AcceptApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive value is the new seminarian id; -6, -10 and -11 are refusals.
        /// Repository Interaction: Calls IApplicationRepository.AcceptAsync().
        /// Response Details: Success with "Application Accepted Successfully." and the seminarian id; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the start.</param>
        /// <returns>ResultArgs containing the new seminarian id.</returns>
        public async Task<ResultArgs> AcceptAsync(AcceptApplicationDTO input)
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

                int outcome = await repository.AcceptAsync(input);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Success, SeminaryMessages.ApplicationAccepted);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(AcceptAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an open application to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Return (Formation Decisions group, checked by FeatureAccessFilter).
        /// Request Flow: ApplicationController.ReturnApplication() -> ApplicationService.ReturnAsync() -> IApplicationRepository.ReturnAsync().
        /// Validation Details: ReturnApplicationDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the return; -6 and -10 are refusals.
        /// Repository Interaction: Calls IApplicationRepository.ReturnAsync().
        /// Response Details: Success with "Application Returned Successfully."; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReturnAsync(ReturnApplicationDTO input)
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

                int outcome = await repository.ReturnAsync(input);
                (result.StatusCode, result.StatusMessage) = AdmissionStatusMap.Describe(outcome, ErrorCodes.Success, SeminaryMessages.ApplicationReturned);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AdmissionsFailed, nameof(ReturnAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
