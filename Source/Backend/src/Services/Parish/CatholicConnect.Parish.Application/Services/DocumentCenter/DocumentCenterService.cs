namespace CatholicConnect.Parish.Application.Services.DocumentCenter
{
    /// <summary>
    /// Business-logic implementation of IDocumentCenterService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Documents Center: the live documents of the token's parish for every role with the right on feature 321 (decision
    ///   D2), the details the staff chose to hide already NULL from the procedure (D4); serves the file of a live document inline for a preview (no file name)
    ///   or as an attachment for a download (the original file name), refuses the download of a View Only document with 403 and any file of a Link document
    ///   with 422 (D3), reads the file under the parish's document folder only, records each served preview and download, and logs failures.
    /// - Phase DC3: the audience rule is applied by the procedure (Selected Families documents reach only their families); a personalised PDF is filled in
    ///   memory with the token user's member and family data through IPdfFormFiller (the filled fields read-only; a blank form when the user has no member);
    ///   an Online Form is read and submitted here, each answer validated against its field on the server, with the staff notified in the same transaction.
    /// - Phase DC4: the preview of a View Only document is watermarked in memory through IPdfWatermarker with the token user's name and the server time
    ///   (DocumentWatermarkSetting); an image becomes a one-page PDF; a watermark failure answers 500 and never serves the file unmarked.
    /// </summary>
    public class DocumentCenterService(IDocumentCenterRepository repository, IFileHandlerService fileHandler, IPdfFormFiller pdfFormFiller, IPdfWatermarker pdfWatermarker, IOptions<DocumentWatermarkSetting> watermarkOptions, UserContextData userContext, ILogger<DocumentCenterService> logger): IDocumentCenterService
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
        /// media type stored at upload; only a served file is recorded as a preview; a missing file is logged and not found. Phase DC4: when
        /// DocumentWatermarkSetting.Enabled is set and the document is not View And Download (View Only; AccessMode 0 before script 923 counts as View Only),
        /// the file (a personalised PDF after it is filled) is watermarked by IPdfWatermarker with "Viewed by {name} · {date time} UTC" (the name from the
        /// token's user: first and last name, else the user name, else the user id; the time from the server clock) and served as application/pdf; a
        /// watermark failure is logged and answered 500 without the file and without recording the preview.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetFileAsync() and RecordActivityAsync().
        /// Response Details: Success with a FileDownloadResult without a file name (a personalised PDF filled for the user; a watermarked PDF for View Only);
        /// UnAuthorized; NotFound; UnprocessableEntity (a Link document or an Online Form); InternalServerError (logged; also a failed watermark).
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

                    var watermark = watermarkOptions.Value;
                    bool isWatermarked = watermark.Enabled && file is not null && file.AccessMode != DocumentLimits.AccessModeViewAndDownload;
                    bool watermarkFailed = false;
                    if (file is not null && content is not null)
                    {
                        content = await PersonaliseAsync(file, content);
                        if (isWatermarked)
                        {
                            var user = userContext.UserDetails.FirstOrDefault();
                            string viewer = ConversionHelper.JoinText(user?.FirstName, user?.LastName, " ") ?? ConversionHelper.TrimToNull(user?.UserName) ?? userContext.UserId.ToString(CultureInfo.InvariantCulture);
                            try
                            {
                                content = pdfWatermarker.Watermark(content, file.ContentType, new DocumentWatermarkDTO { Text = string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentWatermarkText, viewer, ConversionHelper.FormatDateTime(DateTime.UtcNow)), Opacity = watermark.Opacity, IncludeFooter = watermark.IncludeFooter });
                            }
                            catch (Exception ex) when (ex is not OutOfMemoryException)
                            {
                                AppLogger.LogError(logger, ex, ParishLogMessages.DocumentWatermarkFailed, documentId, userContext.UserId);
                                content = null;
                                watermarkFailed = true;
                            }
                        }
                    }

                    if (file is not null && content is not null)
                    {
                        await repository.RecordActivityAsync(file, DocumentLimits.ActivityPreview);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = isWatermarked ? DocumentLimits.PdfContentType : file.ContentType };
                    }
                    else if (watermarkFailed)
                    {
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.InternalServerError;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = access switch
                        {
                            DocumentFileAccess.LinkDocument => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkHasNoFile),
                            DocumentFileAccess.OnlineForm => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormHasNoFile),
                            DocumentFileAccess.NotFound or DocumentFileAccess.Allowed or DocumentFileAccess.ViewOnly => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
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
        /// Response Details: Success with a FileDownloadResult with the original file name (a personalised PDF filled for the user); UnAuthorized; Forbidden
        /// (View Only); NotFound; UnprocessableEntity (a Link document or an Online Form); InternalServerError (logged).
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
                        content = await PersonaliseAsync(file, content);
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
                            DocumentFileAccess.OnlineForm => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormHasNoFile),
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

        /// <summary>
        /// Returns a live Online Form of the parish with its active fields, for the signed-in user to fill in (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The fill-in page of an Online Form document in the Documents Center.
        /// Request Flow: DocumentCenterController.GetCenterForm() -> DocumentCenterService.GetFormAsync() -> IDocumentCenterRepository.GetFormAsync().
        /// Validation Details: A non-positive document is not found without a database call; the request must carry a user.
        /// Business Logic: The procedure applies the live and audience rules; the options of a choice field are read from their stored JSON array.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetFormAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetFormAsync(int documentId)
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
                    var form = documentId > 0 ? await repository.GetFormAsync(documentId) : null;
                    if (form is not null)
                    {
                        DocumentFormService.FillOptions(form.Fields);
                    }

                    result.ResultData = form;
                    (result.StatusCode, result.StatusMessage) = form is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentFormFailed, documentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the signed-in user's form submissions in the parish (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The My Submissions view of the Documents Center.
        /// Request Flow: DocumentCenterController.GetMyFormSubmissions() -> DocumentCenterService.GetMyFormSubmissionsAsync() -> IDocumentCenterRepository.GetMyFormSubmissionsAsync().
        /// Validation Details: MyFormSubmissionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the token's user and parish; searched on the form title; newest first by default.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetMyFormSubmissionsAsync().
        /// Response Details: Success with the page (an empty page with ParishMessages.DocumentCenterNoFormSubmissions); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyFormSubmissionsAsync(MyFormSubmissionQueryDTO query)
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
                    var page = await repository.GetMyFormSubmissionsAsync(query);
                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = page.TotalCount == 0 ? ParishMessages.DocumentCenterNoFormSubmissions : ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyFormSubmissionsFailed, userContext.UserId, userContext.ParishId);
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

        /// <summary>
        /// Submits the signed-in user's answers to a live Online Form of the parish and notifies the staff (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Submit button of an Online Form in the Documents Center.
        /// Request Flow: DocumentCenterController.SubmitCenterForm() -> DocumentCenterService.SubmitFormAsync() -> IDocumentCenterRepository.GetFormAsync() and
        /// SubmitFormAsync().
        /// Validation Details: CenterFormSubmitDTOValidator ran before the action (count, distinct fields); every answer is checked here against the current
        /// field (ValidateAnswers): required, length, number, date (yyyy-MM-dd), email, phone, one of the options, Yes or No; the message names the field label.
        /// Business Logic: Every role with a right on feature 321 may submit (Read is enough); the procedure re-checks the live and audience rules and the fields,
        /// stores the submission with the user's family, and notifies the Admin and Pastor users and the parish's pastor in the same transaction.
        /// Repository Interaction: Calls IDocumentCenterRepository.GetFormAsync() and SubmitFormAsync().
        /// Response Details: Created with "Form Submitted Successfully." and the submission id; UnAuthorized; NotFound; UnprocessableEntity (an answer, or the
        /// form changed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document and the answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SubmitFormAsync(CenterFormSubmitDTO input)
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
                    var form = await repository.GetFormAsync(input.DocumentId);
                    var rows = new List<DocumentFormAnswerRowDTO>();
                    if (form is not null)
                    {
                        DocumentFormService.FillOptions(form.Fields);
                    }

                    string? refusal = form is null ? null : ValidateAnswers(form, input, rows);
                    var outcome = form is null || refusal is not null ? null : await repository.SubmitFormAsync(input.DocumentId, rows, ParishNotificationContents.DocumentFormSubmittedTitle);
                    (result.StatusCode, result.StatusMessage) = form is null || outcome?.Result == (int)DocumentFormStatus.NotFound ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                        : refusal is not null ? (ErrorCodes.UnprocessableEntity, refusal)
                        : outcome!.Result > 0 ? (ErrorCodes.Created, ParishMessages.DocumentFormSubmitted)
                        : (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormChanged);
                    result.ResultData = outcome?.Result > 0 ? outcome.SubmissionId : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SubmitDocumentFormFailed, input.DocumentId, userContext.UserId);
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

        #region Helpers

        /// <summary>
        /// Fills a personalised PDF with the signed-in user's data, in memory (phase DC3). Any other file is returned unchanged. A user without a member, a
        /// file without a field map or a PDF that cannot be filled (logged) gets the blank form.
        /// </summary>
        /// <param name="file">The served file (its IsPersonalised flag and media type decide).</param>
        /// <param name="content">The stored content.</param>
        /// <returns>The content to serve.</returns>
        public async Task<byte[]> PersonaliseAsync(CenterDocumentFileResult file, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (!file.IsPersonalised || !string.Equals(file.ContentType, DocumentLimits.PdfContentType, StringComparison.OrdinalIgnoreCase))
            {
                return content;
            }

            var personalisation = await repository.GetPersonalisationAsync(file.DocumentId, file.FileId);
            if (personalisation?.Data is null || personalisation.FieldMap.Count == 0)
            {
                return content;
            }

            try
            {
                return pdfFormFiller.Fill(content, PersonalValues(personalisation));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentPdfUnreadable, file.DocumentId);
                return content;
            }
        }

        /// <summary>
        /// The values of the mapped PDF fields: each field gets the value of its data key (DocumentPersonalisationKeys); an empty value is left out, so the
        /// field stays blank and fillable.
        /// </summary>
        /// <param name="personalisation">The field map and the user's data (not null).</param>
        /// <returns>The field values by PDF field name.</returns>
        public static Dictionary<string, string> PersonalValues(DocumentPersonalisationResult personalisation)
        {
            ArgumentNullException.ThrowIfNull(personalisation);
            var data = personalisation.Data ?? new DocumentPersonalDataResult();
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in personalisation.FieldMap)
            {
                string? value = row.DataKey switch
                {
                    DocumentPersonalisationKeys.MemberFirstName => data.FirstName,
                    DocumentPersonalisationKeys.MemberLastName => data.LastName,
                    DocumentPersonalisationKeys.MemberFullName => string.Join(' ', new[] { data.FirstName, data.LastName }.Where(part => !string.IsNullOrWhiteSpace(part))),
                    DocumentPersonalisationKeys.MemberDateOfBirth => ConversionHelper.FormatDate(data.DateOfBirth),
                    DocumentPersonalisationKeys.MemberGender => ReportTexts.GenderText(data.Gender),
                    DocumentPersonalisationKeys.MemberEmail => data.Email,
                    DocumentPersonalisationKeys.MemberMobile => data.Mobile,
                    DocumentPersonalisationKeys.FamilyName => data.FamilyName,
                    DocumentPersonalisationKeys.FamilyCode => data.FamilyCode,
                    DocumentPersonalisationKeys.AddressLine => data.AddressLine,
                    DocumentPersonalisationKeys.City => data.City,
                    DocumentPersonalisationKeys.State => data.StateName,
                    DocumentPersonalisationKeys.ZipCode => data.ZipCode,
                    DocumentPersonalisationKeys.ParishName => data.ParishName,
                    DocumentPersonalisationKeys.TodayDate => ConversionHelper.FormatDate(DateTime.UtcNow),
                    _ => null
                };
                value = ConversionHelper.TrimToNull(value);
                if (value is not null)
                {
                    values[row.FieldName] = value;
                }
            }

            return values;
        }

        /// <summary>
        /// Checks every answer of a submission against the current fields of the form and builds the rows to store (phase DC3). Blank optional answers are
        /// left out; a Multiple Choice answer is stored as a JSON array of the chosen options.
        /// </summary>
        /// <param name="form">The form with its active fields (options already read).</param>
        /// <param name="input">The submitted answers.</param>
        /// <param name="rows">Receives the rows to store.</param>
        /// <returns>Null when every answer fits, else the message of the first refusal (it names the field label).</returns>
        public static string? ValidateAnswers(CenterFormResult form, CenterFormSubmitDTO input, List<DocumentFormAnswerRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(form);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(rows);
            var fieldIds = form.Fields.Select(field => field.Id).ToHashSet();
            if (input.Answers.Any(answer => !fieldIds.Contains(answer.FieldId)))
            {
                return ParishMessages.DocumentFormChanged;
            }

            var timeout = TimeSpan.FromMilliseconds(DocumentFormLimits.PatternTimeoutMilliseconds);
            foreach (var field in form.Fields)
            {
                var answer = input.Answers.FirstOrDefault(item => item.FieldId == field.Id);
                bool isMulti = field.FieldType == DocumentFormLimits.FieldMultipleChoice;
                var chosen = isMulti ? (answer?.Values ?? []).Select(ConversionHelper.TrimToNull).OfType<string>().Distinct(StringComparer.Ordinal).ToList() : [];
                string? value = isMulti ? (chosen.Count == 0 ? null : CommonMethods.SerializeObject(chosen)) : ConversionHelper.TrimToNull(answer?.Value);
                int maxLength = field.FieldType == DocumentFormLimits.FieldLongText || isMulti ? DocumentFormLimits.AnswerMaxLength : DocumentFormLimits.TextAnswerMaxLength;
                var message = value is null ? (field.IsRequired ? ParishMessages.DocumentFormAnswerRequired : null)
                    : value.Length > maxLength ? ParishMessages.DocumentFormAnswerTooLong
                    : field.FieldType switch
                    {
                        DocumentFormLimits.FieldNumber => ConversionHelper.TryToDecimalNumber(value, out _) ? null : ParishMessages.DocumentFormAnswerNumber,
                        DocumentFormLimits.FieldDate => ConversionHelper.ToDateOnlyNull(value, DocumentFormLimits.DateFormat) is null ? ParishMessages.DocumentFormAnswerDate : null,
                        DocumentFormLimits.FieldEmail => Regex.IsMatch(value, DocumentFormLimits.EmailPattern, RegexOptions.None, timeout) ? null : ParishMessages.DocumentFormAnswerEmail,
                        DocumentFormLimits.FieldPhone => Regex.IsMatch(value, ProfileLimits.PhonePattern, RegexOptions.None, timeout) && value.Count(char.IsAsciiDigit) >= ProfileLimits.PhoneMinDigits ? null : ParishMessages.DocumentFormAnswerPhone,
                        DocumentFormLimits.FieldSingleChoice => field.Options.Contains(value, StringComparer.Ordinal) ? null : ParishMessages.DocumentFormAnswerChoice,
                        DocumentFormLimits.FieldMultipleChoice => chosen.TrueForAll(option => field.Options.Contains(option, StringComparer.Ordinal)) ? null : ParishMessages.DocumentFormAnswerChoice,
                        DocumentFormLimits.FieldYesNo => value is DocumentFormLimits.YesValue or DocumentFormLimits.NoValue ? null : ParishMessages.DocumentFormAnswerYesNo,
                        _ => null
                    };
                if (message is not null)
                {
                    return string.Format(CultureInfo.InvariantCulture, message, field.Label, maxLength);
                }

                if (value is not null)
                {
                    rows.Add(new DocumentFormAnswerRowDTO { FieldId = field.Id, Value = value });
                }
            }

            return null;
        }

        #endregion Helpers
    }
}
