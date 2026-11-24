namespace CatholicConnect.DPCommon.Application.Services.CongregationDocument
{
    /// <summary>
    /// Business-logic implementation of ICongregationDocumentService for the DPCommon library (the documents of a congregation present in a diocese).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Documents tab of both menus: stores the file under a server-chosen name in DPCommonFilePaths.CongregationDocumentFolder before
    ///   the row, removes the file when the row is refused, deleted or fails, serves a file only through its row, maps the typed procedure outcomes to catalog messages,
    ///   and logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationDocumentService(ICongregationDocumentRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CongregationDocumentService> logger): ICongregationDocumentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the documents of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Documents tab (server-side paging, search, sort and type filter).
        /// Request Flow: {Men|Women}CongregationDocumentController.GetDocuments() -> CongregationDocumentService.GetListAsync() -> ICongregationDocumentRepository.GetListAsync().
        /// Validation Details: CongregationDocumentQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationDocumentRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and type filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationDocumentsFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the Upload Document dialog and the type filter of the Documents tab.
        /// Request Flow: {Men|Women}CongregationDocumentController.GetDocumentTypeOptions() -> CongregationDocumentService.GetTypeOptionsAsync() -> ICongregationDocumentRepository.GetTypeOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: The fixed lookup of script 149.
        /// Repository Interaction: Calls ICongregationDocumentRepository.GetTypeOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the types; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the document types.</returns>
        public async Task<ResultArgs> GetTypeOptionsAsync(CongregationType type)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetTypeOptionsAsync(type);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationDocumentTypesFailed, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents tab; the browser never receives a path.
        /// Request Flow: {Men|Women}CongregationDocumentController.GetDocumentFile() -> CongregationDocumentService.GetFileAsync() -> ICongregationDocumentRepository.GetFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: The row is found by document, diocese and type; the stored name comes from that row (a server-chosen name), never from the request; the content
        /// type is the one the server stored after checking the file.
        /// Repository Interaction: Calls ICongregationDocumentRepository.GetFileAsync().
        /// Response Details: Success with a FileDownloadResult (the stored content type and the client's file name); UnAuthorized; NotFound (no row, or the stored file is
        /// missing: logged); InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetFileAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var file = await repository.GetFileAsync(type, id);
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.CongregationDocumentFolder, file.FileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.CongregationDocumentFileMissing, file.FileName, id);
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationDocumentFileFailed, id, type);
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
        /// Purpose: The Save button of the Upload Document dialog.
        /// Request Flow: {Men|Women}CongregationDocumentController.SaveDocument() -> CongregationDocumentService.AddAsync() -> IFileHandlerService.SaveFileAsAsync() and ICongregationDocumentRepository.AddAsync().
        /// Validation Details: CongregationDocumentDTOValidator ran before the action (PDF, JPEG or PNG by extension and signature, at most 5 MB); the request must carry a
        /// user of a diocese, and the file is checked again here (a file of another kind is BadRequest without being stored).
        /// Business Logic: Stores the file as "{GUID}{extension}" in the documents folder, then the row with the client's name (shown only) and the content type found from
        /// the file; a refused or failed row removes the stored file.
        /// Repository Interaction: Calls ICongregationDocumentRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationDocumentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            bool keep = false;
            try
            {
                string? contentType = input.File is { Length: > 0 } file ? ContentTypeOf(file) : null;
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.File is null || contentType is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = input.File is { Length: > 0 } ? DPCommonMessages.DocumentFileInvalidType : DPCommonMessages.DocumentFileRequired;
                }
                else
                {
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.CongregationDocumentFolder, $"{Guid.NewGuid():N}{Path.GetExtension(input.File.FileName).ToLowerInvariant()}");
                    var record = new CongregationDocumentRecordDTO
                    {
                        PresenceId = input.PresenceId,
                        HouseId = input.HouseId,
                        DocumentTypeId = input.DocumentTypeId,
                        Title = input.Title,
                        DocumentDate = input.DocumentDate,
                        ValidTo = input.ValidTo,
                        FileName = storedName,
                        OriginalFileName = Path.GetFileName(input.File.FileName),
                        ContentType = contentType,
                        SizeBytes = (int)input.File.Length
                    };
                    int saved = await repository.AddAsync(type, record);
                    keep = saved > 0;
                    if (keep)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationDocumentOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationDocumentFailed, input.PresenceId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(keep ? null : storedName);
            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents tab.
        /// Request Flow: {Men|Women}CongregationDocumentController.DeleteDocument() -> CongregationDocumentService.DeleteAsync() -> ICongregationDocumentRepository.DeleteAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A document of another diocese or type answers NotFound (RC3); after the soft delete the stored file is removed (a failure there is logged and
        /// never changes the answer).
        /// Repository Interaction: Calls ICongregationDocumentRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteAsync(type, id);
                    var outcome = (CongregationDocumentOutcome)deleted.Result;
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationDocumentOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                    staleFile = outcome == CongregationDocumentOutcome.Done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationDocumentFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Returns the content type of an uploaded file from its extension and its first bytes (PDF, PNG or JPEG), or null for any other file.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <returns>The content type, or null.</returns>
        public static string? ContentTypeOf(IFormFile file)
        {
            ArgumentNullException.ThrowIfNull(file);
            Span<byte> header = stackalloc byte[CongregationLimits.SignatureLength];
            using var stream = file.OpenReadStream();
            int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
            return CongregationLimits.DocumentContentType(file.FileName, header[..read]);
        }

        /// <summary>
        /// Removes a document file that no row points at (a refused or failed upload, or a deleted document); a failure is logged and never changes the answer.
        /// </summary>
        /// <param name="staleFile">The stored file name, or null.</param>
        public void RemoveStaleFile(string? staleFile)
        {
            if (staleFile is null)
            {
                return;
            }

            try
            {
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.CongregationDocumentFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.CongregationDocumentCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of the document procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationDocumentOutcome outcome)
        {
            return outcome switch
            {
                CongregationDocumentOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationDocumentOutcome.HouseInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.DocumentHouseInvalid),
                CongregationDocumentOutcome.DocumentTypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.DocumentTypeInvalid),
                CongregationDocumentOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.DocumentValidToBeforeDate),
                CongregationDocumentOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
