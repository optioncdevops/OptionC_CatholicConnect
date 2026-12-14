namespace CatholicConnect.Parish.Application.Services.DocumentCenter
{
    /// <summary>
    /// Business-logic implementation of IDocumentCenterService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Documents Center: the live documents of the token's parish for every role with the right on feature 321 (decision
    ///   D2), the details the staff chose to hide already NULL from the procedure (D4); serves the file of a live document inline for a preview (no file name)
    ///   or as an attachment for a download (the original file name), refuses the download of a View Only document with 403 and any file of a Link document
    ///   with 422 (D3), reads the file under the parish's document folder only, records each served preview and download, and logs failures.
    /// </summary>
    public class DocumentCenterService(IDocumentCenterRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<DocumentCenterService> logger): IDocumentCenterService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active categories with their live document counts and the featured live documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The opening view of the Documents Center.
        /// Request Flow: DocumentCenterController.GetDocumentCenterSummary() -> DocumentCenterService.GetSummaryAsync() -> IDocumentCenterRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure applies the live rule and hides what the staff chose to hide.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetSummaryAsync().
        /// Response Details: Success with the summary; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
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
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCenterFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the live documents of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The document list of the Documents Center.
        /// Request Flow: DocumentCenterController.GetCenterDocuments() -> DocumentCenterService.GetDocumentsAsync() -> IDocumentCenterRepository.GetListAsync().
        /// Validation Details: CenterDocumentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure applies the live rule, hides what the staff chose to hide, marks the user's saved
        /// documents (IsSaved) and keeps only them when SavedOnly is on. An empty page stays a success (the DC1 rule) with a message the page shows as its empty
        /// state: no saved documents when SavedOnly is on, else a hint with the office phone of the parish (its landline, else its mobile) when it has one.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetListAsync().
        /// Response Details: Success with the page ("Data retrieved successfully.", or the empty-state message); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDocumentsAsync(CenterDocumentQueryDTO query)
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
                    var page = await repository.GetListAsync(query);
                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = page.TotalCount > 0 ? ErrorMessages.DataRetrievedSuccessfully
                        : query.SavedOnly ? ParishMessages.DocumentCenterNoSaved
                        : string.IsNullOrWhiteSpace(page.OfficePhone) ? ParishMessages.DocumentCenterNoMatch
                        : string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentCenterNoMatchWithPhone, page.OfficePhone);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCenterFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of a live document to show inline, and records the preview.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of a View Only or View And Download document in the browser; the browser never receives a path.
        /// Request Flow: DocumentCenterController.PreviewDocument() -> DocumentCenterService.PreviewDocumentAsync() -> IDocumentCenterRepository.GetFileAsync(),
        /// IFileHandlerService.GetFileAsync() and IDocumentCenterRepository.RecordActivityAsync().
        /// Validation Details: A non-positive document or language is not found without a database call; the request must carry a user.
        /// Business Logic: The procedure applies the live rule and picks the file of the language (or the default file); a Link document is refused; the file is
        /// read under the parish's document folder only and served without a file name (no attachment disposition: the browser shows it inline) with the
        /// media type stored at upload; only a served file is recorded as a preview; a missing file is logged and not found.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetFileAsync() and RecordActivityAsync().
        /// Response Details: Success with a FileDownloadResult without a file name; UnAuthorized; NotFound; UnprocessableEntity (a Link document);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> PreviewDocumentAsync(int documentId, int? languageId)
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
                    var file = documentId > 0 && languageId is null or > 0 ? await repository.GetFileAsync(documentId, languageId, DocumentLimits.ActivityPreview) : null;
                    var access = file is null ? DocumentFileAccess.NotFound : (DocumentFileAccess)file.Result;
                    byte[]? content = file is not null && access == DocumentFileAccess.Allowed ? await fileHandler.GetFileAsync(Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture)), file.StoredFileName) : null;
                    if (access == DocumentFileAccess.Allowed && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.DocumentFileMissing, documentId);
                    }

                    if (file is not null && content is not null)
                    {
                        await repository.RecordActivityAsync(file, DocumentLimits.ActivityPreview);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType };
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = access == DocumentFileAccess.LinkDocument ? (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkHasNoFile) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFileFailed, documentId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of a live View And Download document as a download, and records the download.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download button of a View And Download document; the browser never receives a path.
        /// Request Flow: DocumentCenterController.DownloadDocument() -> DocumentCenterService.DownloadDocumentAsync() -> IDocumentCenterRepository.GetFileAsync(),
        /// IFileHandlerService.GetFileAsync() and IDocumentCenterRepository.RecordActivityAsync().
        /// Validation Details: A non-positive document or language is not found without a database call; the request must carry a user.
        /// Business Logic: The procedure applies the live rule and picks the file of the language (or the default file); a View Only document is refused with
        /// 403 (decision D3, whatever the browser shows) and a Link document with 422; the file is read under the parish's document folder only and served
        /// with the original file name (attachment disposition); only a served file is recorded as a download; a missing file is logged and not found.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetFileAsync() and RecordActivityAsync().
        /// Response Details: Success with a FileDownloadResult with the original file name; UnAuthorized; Forbidden (View Only); NotFound; UnprocessableEntity
        /// (a Link document); InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="languageId">The language of the file, or null for the default file.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> DownloadDocumentAsync(int documentId, int? languageId)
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
                    var file = documentId > 0 && languageId is null or > 0 ? await repository.GetFileAsync(documentId, languageId, DocumentLimits.ActivityDownload) : null;
                    var access = file is null ? DocumentFileAccess.NotFound : (DocumentFileAccess)file.Result;
                    byte[]? content = file is not null && access == DocumentFileAccess.Allowed ? await fileHandler.GetFileAsync(Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture)), file.StoredFileName) : null;
                    if (access == DocumentFileAccess.Allowed && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.DocumentFileMissing, documentId);
                    }

                    if (file is not null && content is not null)
                    {
                        await repository.RecordActivityAsync(file, DocumentLimits.ActivityDownload);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType, FileName = file.OriginalFileName };
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = access switch
                        {
                            DocumentFileAccess.ViewOnly => (ErrorCodes.Forbidden, ParishMessages.DocumentDownloadNotAllowed),
                            DocumentFileAccess.LinkDocument => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkHasNoFile),
                            DocumentFileAccess.NotFound or DocumentFileAccess.Allowed => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFileFailed, documentId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the signed-in user's downloads of the last 90 days.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Downloads view of the Documents Center.
        /// Request Flow: DocumentCenterController.GetMyDownloads() -> DocumentCenterService.GetMyDownloadsAsync() -> IDocumentCenterRepository.GetMyDownloadsAsync().
        /// Validation Details: MyDownloadQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the token's user and parish; each download row says whether the document can still be downloaded (live, View And Download).
        /// Repository Interaction: Calls IDocumentCenterRepository.GetMyDownloadsAsync().
        /// Response Details: Success with the page (an empty page included, then with ParishMessages.DocumentCenterNoDownloads as the message for the empty state); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyDownloadsAsync(MyDownloadQueryDTO query)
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
                    var page = await repository.GetMyDownloadsAsync(query);
                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = page.TotalCount == 0 ? ParishMessages.DocumentCenterNoDownloads : ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyDownloadsFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live document of the parish to the signed-in user's saved list (the star).
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a document in the Documents Center.
        /// Request Flow: DocumentCenterController.SaveCenterDocument() -> DocumentCenterService.SaveDocumentAsync() -> IDocumentCenterRepository.SaveAsync().
        /// Validation Details: CenterDocumentSaveDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Every role with a right on feature 321 may keep its own list (Read is enough); saving a document twice is not an error.
        /// Repository Interaction: Calls IDocumentCenterRepository.SaveAsync().
        /// Response Details: Success with "Document Added To Saved."; UnAuthorized; NotFound (not a live document of the parish); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveDocumentAsync(CenterDocumentSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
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
                    bool saved = (await repository.SaveAsync(input.DocumentId)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = saved ? (ErrorCodes.Success, ParishMessages.DocumentSavedToList) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCenterDocumentFailed, input.DocumentId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a document from the signed-in user's saved list.
        /// </summary>
        /// <remarks>
        /// Purpose: Clear the star of a document in the Documents Center.
        /// Request Flow: DocumentCenterController.UnsaveCenterDocument() -> DocumentCenterService.UnsaveDocumentAsync() -> IDocumentCenterRepository.UnsaveAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only the token's user's row of a document of the parish is removed; removing a document that is not saved is not an error.
        /// Repository Interaction: Calls IDocumentCenterRepository.UnsaveAsync().
        /// Response Details: Success with "Document Removed From Saved."; UnAuthorized; NotFound (a non-positive id); InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UnsaveDocumentAsync(int documentId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (documentId <= 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    _ = await repository.UnsaveAsync(documentId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ParishMessages.DocumentRemovedFromSaved;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCenterDocumentFailed, documentId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
