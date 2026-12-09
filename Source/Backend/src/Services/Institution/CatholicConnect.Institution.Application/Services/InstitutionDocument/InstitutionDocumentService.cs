namespace CatholicConnect.Institution.Application.Services.InstitutionDocument
{
    /// <summary>
    /// Business-logic implementation of IInstitutionDocumentService for the Institution microservice (Documents, Institutions phase IN3).
    /// Service Responsibility:
    /// - Stores an uploaded file under a server-chosen name in InstitutionFilePaths.DocumentFolder (below the service's ApplicationFilePath:Doc_BasePath) before the row, removes
    ///   the file when the row is refused, fails or is deleted, serves a file only through its row (the token's institution), maps the procedure outcomes to catalog messages and
    ///   owns every ResultArgs.
    /// </summary>
    public class InstitutionDocumentService(IInstitutionDocumentRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<InstitutionDocumentService> logger): IInstitutionDocumentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents list (server-side paging, search, sort and type filter).
        /// Request Flow: InstitutionDocumentController.GetDocuments() -> InstitutionDocumentService.GetListAsync() -> IInstitutionDocumentRepository.GetListAsync().
        /// Validation Details: InstitutionDocumentQueryDTOValidator ran before the action; the token must carry an account and an institution.
        /// Business Logic: The query is passed on as given.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing a PagedResult of InstitutionDocumentResult.</returns>
        public async Task<ResultArgs> GetListAsync(InstitutionDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.GetDocumentsFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one document of the institution with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Document page.
        /// Request Flow: InstitutionDocumentController.GetDocumentById() -> InstitutionDocumentService.GetByIdAsync() -> IInstitutionDocumentRepository.GetByIdAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: A document of another institution answers NotFound.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the document; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing an InstitutionDocumentDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var document = await repository.GetByIdAsync(id);
                    result.StatusCode = document is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = document is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = document;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.GetDocumentsFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the upload and edit pages and the type filter of the list.
        /// Request Flow: InstitutionDocumentController.GetDocumentTypes() -> InstitutionDocumentService.GetTypesAsync() -> IInstitutionDocumentRepository.GetTypesAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: The fixed shared list of README section 9.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.GetTypesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the types; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a list of InstitutionDocumentTypeResult.</returns>
        public async Task<ResultArgs> GetTypesAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetTypesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.GetDocumentsFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents list; the browser never receives a path and the folder is never a web folder.
        /// Request Flow: InstitutionDocumentController.GetDocumentFile() -> InstitutionDocumentService.GetFileAsync() -> IInstitutionDocumentRepository.GetFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: The row is found by document and institution; the stored name comes from that row, never from the request; the content type is the one the server
        /// stored after checking the file.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.GetFileAsync().
        /// Response Details: Success with a FileDownloadResult (stored content type, the client's file name); UnAuthorized; NotFound (no row, or the file is missing: logged);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetFileAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var file = await repository.GetFileAsync(id);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(InstitutionFilePaths.DocumentFolder, file.FileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, InstitutionDocumentLogMessages.DocumentFileMissing, id, userContext.InstitutionId);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType, FileName = file.OriginalFileName };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.GetDocumentFileFailed, id, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Upload Document page.
        /// Request Flow: InstitutionDocumentController.SaveDocument() -> InstitutionDocumentService.AddAsync() -> IFileHandlerService.SaveFileAsAsync() and IInstitutionDocumentRepository.AddAsync().
        /// Validation Details: InstitutionDocumentDTOValidator ran before the action (PDF, JPEG or PNG by extension and first bytes, at most 5 MB); FeatureAccessFilter checked
        /// Read/Write on Documents; the token must carry an account and an institution; the file is checked again here (another kind is BadRequest and never stored).
        /// Business Logic: Stores the file as "{GUID}{extension}", then the row with the client's name (shown only) and the content type found from the file; a refused or failed
        /// row removes the stored file.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; UnprocessableEntity (type, dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(InstitutionDocumentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            try
            {
                string? contentType = null;
                if (input.File is { Length: > 0 } file)
                {
                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    contentType = CongregationLimits.DocumentContentType(file.FileName, header.AsSpan(0, read));
                }

                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is null || contentType is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = input.File is { Length: > 0 } ? InstitutionDocumentMessages.FileInvalidType : InstitutionDocumentMessages.FileRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.File, InstitutionFilePaths.DocumentFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}");
                    var record = new InstitutionDocumentRecordDTO
                    {
                        DocumentTypeId = input.DocumentTypeId,
                        Title = input.Title,
                        DocumentDate = input.DocumentDate,
                        ValidTo = input.ValidTo,
                        Notes = input.Notes,
                        FileName = storedName,
                        OriginalFileName = Path.GetFileName(input.File.FileName),
                        ContentType = contentType,
                        SizeBytes = (int)input.File.Length
                    };
                    int saved = await repository.AddAsync(record);
                    keep = saved > 0;
                    (result.StatusCode, result.StatusMessage) = keep ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (InstitutionDocumentOutcome)saved switch
                    {
                        InstitutionDocumentOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        InstitutionDocumentOutcome.DocumentTypeInvalid => (ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.DocumentTypeInvalid),
                        InstitutionDocumentOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.ValidToBeforeDate),
                        InstitutionDocumentOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = keep ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.SaveDocumentFailed, 0, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (!keep && storedName is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(InstitutionFilePaths.DocumentFolder, storedName));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, InstitutionDocumentLogMessages.DocumentCleanupFailed, storedName);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the described fields of a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Document page (type, title, dates, notes; the file is not replaced: delete and upload again).
        /// Request Flow: InstitutionDocumentController.UpdateDocument() -> InstitutionDocumentService.UpdateAsync() -> IInstitutionDocumentRepository.UpdateAsync().
        /// Validation Details: InstitutionDocumentUpdateDTOValidator ran before the action; FeatureAccessFilter checked Read/Write on Documents; the token must carry an account and an institution.
        /// Business Logic: A document of another institution answers NotFound.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity (type, dates); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(InstitutionDocumentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = (InstitutionDocumentOutcome)await repository.UpdateAsync(input) switch
                    {
                        InstitutionDocumentOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        InstitutionDocumentOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        InstitutionDocumentOutcome.DocumentTypeInvalid => (ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.DocumentTypeInvalid),
                        InstitutionDocumentOutcome.DatesInvalid => (ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.ValidToBeforeDate),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.SaveDocumentFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents list.
        /// Request Flow: InstitutionDocumentController.DeleteDocument() -> InstitutionDocumentService.DeleteAsync() -> IInstitutionDocumentRepository.DeleteAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: FeatureAccessFilter checked Read/Write on Documents; the token must carry an account and an institution.
        /// Business Logic: Soft delete of the row; the stored file is then removed from the folder (backend 0.18; a failure there is logged and never changes the answer).
        /// A document of another institution answers NotFound.
        /// Repository Interaction: Calls IInstitutionDocumentRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteAsync(id);
                    bool done = (InstitutionDocumentOutcome)deleted.Result == InstitutionDocumentOutcome.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionDocumentLogMessages.DeleteDocumentFailed, id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(InstitutionFilePaths.DocumentFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, InstitutionDocumentLogMessages.DocumentCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
