namespace CatholicConnect.Parish.Application.Services.DocumentLibrary
{
    /// <summary>
    /// Business-logic implementation of IDocumentLibraryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Document Library: only the parish Admin (role 1) and the Pastor (role 6) of the token may change a category or a
    ///   document (decision D1, on top of the Read/Write right on feature 320); checks an uploaded file by its first bytes (PDF, PNG, JPEG, a zip package for
    ///   DOCX and XLSX, an OLE file for DOC and XLS) against its extension and the access mode, never trusting the content type the browser sent; stores it under
    ///   a server-chosen name (a GUID and the extension) in the parish's document folder and removes it again when the save is refused or fails; serves a file
    ///   inline for the staff preview; maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures. The parish and the
    ///   user are the token's.
    /// - Phase DC3: the audience of a document (All Parishioners or Selected Families) and its family picker; a personalised document's file must be a PDF
    ///   with at least one form field (read through IPdfFormFiller, in memory); the PDF fields and the field map of a file; the Online Form access mode.
    /// </summary>
    public class DocumentLibraryService(IDocumentLibraryRepository repository, IFileHandlerService fileHandler, IPdfFormFiller pdfFormFiller, UserContextData userContext, ILogger<DocumentLibraryService> logger): IDocumentLibraryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the document categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Categories grid of the Document Library.
        /// Request Flow: DocumentLibraryController.GetDocumentCategories() -> DocumentLibraryService.GetCategoriesAsync() -> IDocumentLibraryRepository.GetCategoryListAsync().
        /// Validation Details: DocumentCategoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure adds the six default categories when the parish has none.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetCategoryListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional active filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCategoriesAsync(DocumentCategoryQueryDTO query)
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
                    result.ResultData = await repository.GetCategoryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The category edit form.
        /// Request Flow: DocumentLibraryController.GetDocumentCategory() -> DocumentLibraryService.GetCategoryAsync() -> IDocumentLibraryRepository.GetCategoryByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A category of another parish or a deleted one is not found.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetCategoryByIdAsync().
        /// Response Details: Success with the category; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs containing the category.</returns>
        public async Task<ResultArgs> GetCategoryAsync(int id)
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
                    var category = id > 0 ? await repository.GetCategoryByIdAsync(id) : null;
                    result.ResultData = category;
                    (result.StatusCode, result.StatusMessage) = category is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the document form: the active categories, the languages, the access modes and the statuses.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the document form and the filters of the grid.
        /// Request Flow: DocumentLibraryController.GetDocumentCategoryOptions() -> DocumentLibraryService.GetOptionsAsync() -> IDocumentLibraryRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Four short lists of the parish and the shared languages.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the documents of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents grid of the Document Library.
        /// Request Flow: DocumentLibraryController.GetLibraryDocuments() -> DocumentLibraryService.GetDocumentsAsync() -> IDocumentLibraryRepository.GetDocumentListAsync().
        /// Validation Details: DocumentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; drafts are included.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetDocumentListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDocumentsAsync(DocumentQueryDTO query)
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
                    result.ResultData = await repository.GetDocumentListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLibraryDocumentsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one document of the parish with its current files and counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The document edit form and its file list.
        /// Request Flow: DocumentLibraryController.GetLibraryDocument() -> DocumentLibraryService.GetDocumentAsync() -> IDocumentLibraryRepository.GetDocumentByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A document of another parish or a deleted one is not found.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetDocumentByIdAsync().
        /// Response Details: Success with the document; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs containing the document.</returns>
        public async Task<ResultArgs> GetDocumentAsync(int id)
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
                    var document = id > 0 ? await repository.GetDocumentByIdAsync(id) : null;
                    result.ResultData = document;
                    (result.StatusCode, result.StatusMessage) = document is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLibraryDocumentsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one file (current or replaced) of a document of the parish, to show inline.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff preview of a file; the browser never receives a path. No activity is recorded (the counts are the parishioners').
        /// Request Flow: DocumentLibraryController.GetLibraryDocumentFile() -> DocumentLibraryService.GetDocumentFileAsync() -> IDocumentLibraryRepository.GetDocumentFileAsync()
        /// and IFileHandlerService.GetFileAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the parish's document folder only, with the media type stored at upload; no file name, so the answer has no
        /// attachment disposition and the browser shows it inline; a file of another document or parish, or a missing file (logged), answers NotFound.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetDocumentFileAsync().
        /// Response Details: Success with a FileDownloadResult without a file name; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file row.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetDocumentFileAsync(int documentId, int fileId)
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
                    var file = documentId > 0 && fileId > 0 ? await repository.GetDocumentFileAsync(documentId, fileId) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture)), file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.DocumentFileMissing, documentId);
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
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType };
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
        /// Returns one page of who previewed or downloaded a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activity panel of a document in the Document Library.
        /// Request Flow: DocumentLibraryController.GetDocumentActivity() -> DocumentLibraryService.GetDocumentActivityAsync() -> IDocumentLibraryRepository.GetActivityListAsync().
        /// Validation Details: DocumentActivityQueryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: A document of another parish or a deleted one is not found; the page lists the user, the kind (1 Preview, 2 Download), the language
        /// of the file and the time (UTC).
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetActivityListAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden (not the Admin or the Pastor: the list names parishioners); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The document, the activity filter and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDocumentActivityAsync(DocumentActivityQueryDTO query)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var page = await repository.GetActivityListAsync(query);
                    result.ResultData = page;
                    (result.StatusCode, result.StatusMessage) = page is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the portal pages a Link document may open.
        /// </summary>
        /// <remarks>
        /// Purpose: The portal page list of the document form; a link that starts with / must be one of these pages (the procedure refuses any other).
        /// Request Flow: DocumentLibraryController.GetDocumentPortalPages() -> DocumentLibraryService.GetPortalPagesAsync() -> IDocumentLibraryRepository.GetPortalPagesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The active menu pages with a route that the Member role of the parish may open.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetPortalPagesAsync().
        /// Response Details: Success with the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetPortalPagesAsync()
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
                    result.ResultData = await repository.GetPortalPagesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentCategoriesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the activity report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activity report of the Document Library.
        /// Request Flow: DocumentLibraryController.GetDocumentActivityReport() -> DocumentLibraryService.GetActivityReportAsync() -> IDocumentLibraryRepository.GetActivityReportAsync().
        /// Validation Details: DocumentActivityReportQueryDTOValidator ran before the action (both days required, the end on or after the start, at most
        /// DocumentLimits.ReportMaxDays days); the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: Per live document of the parish the previews, downloads and distinct users of the period.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetActivityReportAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden (not the Admin or the Pastor); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period, the category and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivityReportAsync(DocumentActivityReportQueryDTO query)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    result.ResultData = await repository.GetActivityReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the published documents that expire in the next 30 days.
        /// </summary>
        /// <remarks>
        /// Purpose: The Expiring Soon report of the Document Library.
        /// Request Flow: DocumentLibraryController.GetExpiringDocuments() -> DocumentLibraryService.GetExpiringDocumentsAsync() -> IDocumentLibraryRepository.GetExpiringAsync().
        /// Validation Details: ExpiringDocumentQueryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: Published, not deleted documents of the parish whose expiry day is between today and today + 30 days, with the days left.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetExpiringAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden (not the Admin or the Pastor); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The category and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetExpiringDocumentsAsync(ExpiringDocumentQueryDTO query)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    result.ResultData = await repository.GetExpiringAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDocumentReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the live, active families of the parish for the audience picker (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The family picker of a Selected Families document.
        /// Request Flow: DocumentLibraryController.GetDocumentFamilies() -> DocumentLibraryService.GetFamiliesAsync() -> IDocumentLibraryRepository.GetFamiliesAsync().
        /// Validation Details: DocumentFamilyQueryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: The parish is the token's; the search matches the family code or name; always by family name.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetFamiliesAsync().
        /// Response Details: Success with the page; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFamiliesAsync(DocumentFamilyQueryDTO query)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    result.ResultData = await repository.GetFamiliesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DocumentPersonalisationFailed, 0, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the AcroForm fields of one PDF file of a document of the parish (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The field list of the field map editor of a personalised document.
        /// Request Flow: DocumentLibraryController.GetDocumentFormFields() -> DocumentLibraryService.GetFormFieldsAsync() -> IDocumentLibraryRepository.GetDocumentFileAsync(),
        /// IFileHandlerService.GetFileAsync() and IPdfFormFiller.ReadFields().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: Reads the file under the parish's document folder only, in memory; a file that is not a PDF or a PDF that cannot be read is refused
        /// (422); a missing file (logged) is not found.
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetDocumentFileAsync().
        /// Response Details: Success with the fields (name, type, fillable); UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing the fields.</returns>
        public async Task<ResultArgs> GetFormFieldsAsync(int documentId, int fileId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentFormRoleForbidden;
                }
                else
                {
                    var file = documentId > 0 && fileId > 0 ? await repository.GetDocumentFileAsync(documentId, fileId) : null;
                    bool isPdf = file is not null && string.Equals(file.ContentType, DocumentLimits.PdfContentType, StringComparison.OrdinalIgnoreCase);
                    byte[]? content = isPdf ? await fileHandler.GetFileAsync(Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture)), file!.StoredFileName) : null;
                    if (isPdf && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.DocumentFileMissing, documentId);
                    }

                    IReadOnlyList<PdfFormFieldResult>? fields = null;
                    if (content is not null)
                    {
                        try
                        {
                            fields = pdfFormFiller.ReadFields(content);
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentPdfUnreadable, documentId);
                        }
                    }

                    (result.StatusCode, result.StatusMessage) = file is null || (isPdf && content is null) ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                        : !isPdf ? (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFileNotPdf)
                        : fields is null ? (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPdfUnreadable)
                        : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = fields;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DocumentPersonalisationFailed, documentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the fixed catalog of the personalisation data keys (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The data key select of the field map editor.
        /// Request Flow: DocumentLibraryController.GetPersonalisationKeys() -> DocumentLibraryService.GetPersonalisationKeys().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The catalog is DocumentPersonalisationKeys, in code; no database call.
        /// Repository Interaction: None.
        /// Response Details: Success with the keys and labels; UnAuthorized.
        /// </remarks>
        /// <returns>ResultArgs containing the keys.</returns>
        public ResultArgs GetPersonalisationKeys()
        {
            var result = new ResultArgs();
            if (userContext.UserId <= 0)
            {
                result.StatusCode = ErrorCodes.UnAuthorized;
                result.StatusMessage = ErrorMessages.UnAuthorized;
            }
            else
            {
                result.ResultData = DocumentPersonalisationKeys.All.Select(key => new DocumentPersonalisationKeyResult { Key = key.Key, Label = key.Value }).ToList();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the category add form.
        /// Request Flow: DocumentLibraryController.SaveDocumentCategory() -> DocumentLibraryService.AddCategoryAsync() -> IDocumentLibraryRepository.AddCategoryAsync().
        /// Validation Details: DocumentCategoryDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: The procedure checks that the name is free in the parish; maps the outcome (MapRefusal).
        /// Repository Interaction: Calls IDocumentLibraryRepository.AddCategoryAsync().
        /// Response Details: Created with "Saved successfully." and the new id; UnAuthorized; Forbidden (not the Admin or the Pastor); NotFound (the parish is
        /// gone); Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The category form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddCategoryAsync(DocumentCategoryDTO input)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var saved = await repository.AddCategoryAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((DocumentSaveStatus)saved.Result, ParishMessages.DocumentCategoryNameExists);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentCategoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks and stores the file and adds a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the document add form.
        /// Request Flow: DocumentLibraryController.SaveDocument() -> DocumentLibraryService.AddDocumentAsync() -> IFileHandlerService.SaveFileAsAsync() and IDocumentLibraryRepository.AddDocumentAsync().
        /// Validation Details: DocumentDTOValidator ran before the action (the fields, a file of at most 10 MB with an extension the access mode accepts and its
        /// language, none for a Link document); the request must carry a user whose role is the Admin or the Pastor (D1); the file's first bytes must agree with
        /// its extension and the access mode (ResolveFileType), else nothing is stored.
        /// Business Logic: Takes the stored extension and the media type from the content (never from the client), stores the file under a server-chosen name in
        /// the parish's document folder, then records the document; the file of a refused or failed insert is removed; maps the procedure outcome (MapRefusal).
        /// When NotifyParishioners is on and the document is added Published and live today, the procedure notifies every parishioner but the publisher.
        /// Repository Interaction: Calls IDocumentLibraryRepository.AddDocumentAsync().
        /// Response Details: Created with "Saved successfully." (or "Saved successfully. Parishioners notified: n." when notifications were written) and the new
        /// id; UnAuthorized; Forbidden; UnprocessableEntity (the file's content, the category, the language, the files and the access mode, a portal link that
        /// is not a parishioner page); NotFound; Conflict (the title exists, the featured limit); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document form with its file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddDocumentAsync(DocumentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            string folder = Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture));
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    DocumentFileSaveDTO? file = null;
                    string? refusal = null;
                    if (input.File is { Length: > 0 })
                    {
                        (string extension, string contentType, refusal) = ResolveFileType(await FileSignature.ReadHeaderAsync(input.File, DocumentLimits.SignatureLength), input.File.FileName, input.AccessMode);
                        refusal ??= input.IsPersonalised ? await CheckPersonalisedFileAsync(input.File, extension) : null;
                        if (refusal is null)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.File, folder, $"{Guid.NewGuid():N}{extension}");
                            file = new DocumentFileSaveDTO { LanguageId = input.LanguageId ?? 0, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, FileExtension = extension, ContentType = contentType, SizeBytes = checked((int)input.File.Length) };
                        }
                    }

                    if (refusal is not null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = refusal;
                    }
                    else
                    {
                        var saved = await repository.AddDocumentAsync(input, file, ParishNotificationContents.DocumentPublishedTitle);
                        string savedMessage = saved.NotifiedCount > 0 ? string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentSavedNotified, saved.NotifiedCount) : ErrorMessages.SavedSuccessfully;
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, savedMessage) : MapRefusal((DocumentSaveStatus)saved.Result, ParishMessages.DocumentTitleExists);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(folder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Sends the due-date reminders of one batch of documents of every parish.
        /// </summary>
        /// <remarks>
        /// Purpose: One round of the DocumentReminderWorker background job.
        /// Request Flow: DocumentReminderWorker -> DocumentLibraryService.SendDueRemindersAsync() -> IDocumentLibraryRepository.SendDueRemindersAsync().
        /// Validation Details: None; the job is not a request and carries no user; the values come from the typed DocumentReminder settings.
        /// Business Logic: Asks the procedure to remind at most BatchSize documents whose due date is at most DaysBefore days away and logs the counts when
        /// anything was sent.
        /// Repository Interaction: Calls IDocumentLibraryRepository.SendDueRemindersAsync().
        /// Response Details: Success with a DocumentReminderResult; InternalServerError (logged); the job never throws.
        /// </remarks>
        /// <param name="setting">The DocumentReminder settings.</param>
        /// <returns>ResultArgs containing the counts.</returns>
        public async Task<ResultArgs> SendDueRemindersAsync(DocumentReminderSetting setting)
        {
            ArgumentNullException.ThrowIfNull(setting);
            var result = new ResultArgs();
            try
            {
                var sent = await repository.SendDueRemindersAsync(setting.DaysBefore, setting.BatchSize, ParishNotificationContents.DocumentDueTitle);
                result.ResultData = sent;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                if (sent.Documents > 0)
                {
                    AppLogger.LogInformation(logger, null, ParishLogMessages.DocumentRemindersSent, sent.Documents, sent.Notifications);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DocumentRemindersFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the category edit form (a category is deactivated here, never deleted while it holds documents).
        /// Request Flow: DocumentLibraryController.UpdateDocumentCategory() -> DocumentLibraryService.UpdateCategoryAsync() -> IDocumentLibraryRepository.UpdateCategoryAsync().
        /// Validation Details: DocumentCategoryUpdateDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: The procedure checks the row and that the name is free in the parish; maps the outcome (MapRefusal).
        /// Repository Interaction: Calls IDocumentLibraryRepository.UpdateCategoryAsync().
        /// Response Details: Success with "Updated successfully."; UnAuthorized; Forbidden; NotFound; Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The category form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCategoryAsync(DocumentCategoryUpdateDTO input)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var status = (DocumentSaveStatus)(await repository.UpdateCategoryAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status, ParishMessages.DocumentCategoryNameExists);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentCategoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates a document of the parish, and checks, stores and adds or replaces the file of one language when one is sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the document edit form.
        /// Request Flow: DocumentLibraryController.UpdateDocument() -> DocumentLibraryService.UpdateDocumentAsync() -> IFileHandlerService.SaveFileAsAsync() and IDocumentLibraryRepository.UpdateDocumentAsync().
        /// Validation Details: DocumentUpdateDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1); a new
        /// file's first bytes must agree with its extension and the access mode (ResolveFileType), else nothing is stored or changed.
        /// Business Logic: Without a file the files are kept; with one, it is stored first under a server-chosen name and the procedure makes it the current file
        /// of its language, the replaced one staying as history (row and stored file); a switch to Link retires the current files; the procedure checks the
        /// files against the access mode as they will be; after a refused or failed update the new file is removed; maps the outcome (MapRefusal).
        /// Repository Interaction: Calls IDocumentLibraryRepository.UpdateDocumentAsync().
        /// Response Details: Success with "Updated successfully."; UnAuthorized; Forbidden; UnprocessableEntity (including a portal link that is not a parishioner page); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document form with the identifier and the optional file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDocumentAsync(DocumentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            string folder = Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture));
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    DocumentFileSaveDTO? file = null;
                    string? refusal = null;
                    if (input.File is { Length: > 0 })
                    {
                        (string extension, string contentType, refusal) = ResolveFileType(await FileSignature.ReadHeaderAsync(input.File, DocumentLimits.SignatureLength), input.File.FileName, input.AccessMode);
                        refusal ??= input.IsPersonalised ? await CheckPersonalisedFileAsync(input.File, extension) : null;
                        if (refusal is null)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.File, folder, $"{Guid.NewGuid():N}{extension}");
                            file = new DocumentFileSaveDTO { LanguageId = input.LanguageId ?? 0, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, FileExtension = extension, ContentType = contentType, SizeBytes = checked((int)input.File.Length) };
                        }
                    }

                    if (refusal is not null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = refusal;
                    }
                    else
                    {
                        var status = (DocumentSaveStatus)(await repository.UpdateDocumentAsync(input, file)).Result;
                        (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status, ParishMessages.DocumentTitleExists);
                        staleFile = status == DocumentSaveStatus.Done ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(folder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Publishes or unpublishes a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish and Unpublish actions of the grid.
        /// Request Flow: DocumentLibraryController.SetDocumentStatus() -> DocumentLibraryService.SetDocumentStatusAsync() -> IDocumentLibraryRepository.SetStatusAsync().
        /// Validation Details: DocumentStatusDTOValidator ran before the action; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: The procedure refuses to publish a featured document when the parish already has four featured published documents; when a draft
        /// becomes published, it is live today and NotifyParishioners is on, it notifies every parishioner but the publisher once; maps the outcome.
        /// Repository Interaction: Calls IDocumentLibraryRepository.SetStatusAsync().
        /// Response Details: Success with "Updated successfully." (or "Updated successfully. Parishioners notified: n."); UnAuthorized; Forbidden; NotFound;
        /// Conflict (the featured limit); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document, the new status and the notify flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetDocumentStatusAsync(DocumentStatusDTO input)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var outcome = await repository.SetStatusAsync(input, ParishNotificationContents.DocumentPublishedTitle);
                    var status = (DocumentSaveStatus)outcome.Result;
                    string updatedMessage = outcome.NotifiedCount > 0 ? string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentPublishedNotified, outcome.NotifiedCount) : ErrorMessages.UpdatedSuccessfully;
                    (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, updatedMessage) : MapRefusal(status, ParishMessages.DocumentTitleExists);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the field map of one current PDF file of a personalised document of the parish (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the field map editor.
        /// Request Flow: DocumentLibraryController.SaveDocumentFieldMap() -> DocumentLibraryService.SaveFieldMapAsync() -> IDocumentLibraryRepository.GetDocumentFileAsync(),
        /// IFileHandlerService.GetFileAsync(), IPdfFormFiller.ReadFields() and IDocumentLibraryRepository.SaveFieldMapAsync().
        /// Validation Details: DocumentFieldMapDTOValidator ran before the action (names, catalog keys, count, duplicates); the request must carry a user whose
        /// role is the Admin or the Pastor (D1).
        /// Business Logic: Every field name must be a text field of the PDF (422 naming the field); the procedure replaces the map of the current file of a
        /// personalised document (a document that is not personalised: 422; not a current file of the parish: 404).
        /// Repository Interaction: Calls IDocumentLibraryRepository.GetDocumentFileAsync() and SaveFieldMapAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The document, the file and the rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveFieldMapAsync(DocumentFieldMapDTO input)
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
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var file = await repository.GetDocumentFileAsync(input.DocumentId, input.FileId);
                    bool isPdf = file is not null && string.Equals(file.ContentType, DocumentLimits.PdfContentType, StringComparison.OrdinalIgnoreCase);
                    byte[]? content = isPdf ? await fileHandler.GetFileAsync(Path.Combine(ParishFilePaths.DocumentFolder, userContext.ParishId.ToString(CultureInfo.InvariantCulture)), file!.StoredFileName) : null;
                    IReadOnlyList<PdfFormFieldResult>? fields = null;
                    if (content is not null)
                    {
                        try
                        {
                            fields = pdfFormFiller.ReadFields(content);
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentPdfUnreadable, input.DocumentId);
                        }
                    }

                    var textFields = fields?.Where(field => field.FieldType == DocumentLimits.PdfFieldText).Select(field => field.Name).ToHashSet(StringComparer.Ordinal);
                    string? unknown = textFields is null ? null : input.Fields.Select(row => row.FieldName).FirstOrDefault(name => !textFields.Contains(name));
                    if (file is null || (isPdf && content is null))
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (!isPdf || textFields is null || unknown is not null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = !isPdf ? ParishMessages.DocumentPersonalisedNeedsPdf
                            : textFields is null ? ParishMessages.DocumentPdfUnreadable
                            : string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentFieldMapFieldUnknown, unknown);
                    }
                    else
                    {
                        var status = (DocumentSaveStatus)(await repository.SaveFieldMapAsync(input)).Result;
                        (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status, ParishMessages.DocumentTitleExists);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DocumentPersonalisationFailed, input.DocumentId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document category of the parish that holds no document.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Categories grid.
        /// Request Flow: DocumentLibraryController.DeleteDocumentCategory() -> DocumentLibraryService.DeleteCategoryAsync() -> IDocumentLibraryRepository.DeleteCategoryAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: Soft delete; a category that holds documents is refused (it can be deactivated instead); maps the outcome (MapRefusal).
        /// Repository Interaction: Calls IDocumentLibraryRepository.DeleteCategoryAsync().
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; Forbidden; NotFound; Conflict (in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCategoryAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var status = id > 0 ? (DocumentSaveStatus)(await repository.DeleteCategoryAsync(id)).Result : DocumentSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status, ParishMessages.DocumentCategoryNameExists);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentCategoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Documents grid.
        /// Request Flow: DocumentLibraryController.DeleteDocument() -> DocumentLibraryService.DeleteDocumentAsync() -> IDocumentLibraryRepository.DeleteDocumentAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: Soft delete; the file rows and the stored files are kept with the row (history and the counts).
        /// Repository Interaction: Calls IDocumentLibraryRepository.DeleteDocumentAsync().
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDocumentAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var status = id > 0 ? (DocumentSaveStatus)(await repository.DeleteDocumentAsync(id)).Result : DocumentSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status, ParishMessages.DocumentTitleExists);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the current file of one language of a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file of the document form.
        /// Request Flow: DocumentLibraryController.RemoveDocumentFile() -> DocumentLibraryService.RemoveDocumentFileAsync() -> IDocumentLibraryRepository.RemoveFileAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user whose role is the Admin or the Pastor (D1).
        /// Business Logic: The row becomes history and the stored file is kept; the only file of a View Only or View And Download document is refused.
        /// Repository Interaction: Calls IDocumentLibraryRepository.RemoveFileAsync().
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity (the last file); InternalServerError (logged).
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <param name="fileId">The current file row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveDocumentFileAsync(int documentId, int fileId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId is not (ParishRoleIds.Admin or ParishRoleIds.Pastor))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ParishMessages.DocumentLibraryRoleForbidden;
                }
                else
                {
                    var status = documentId > 0 && fileId > 0 ? (DocumentSaveStatus)(await repository.RemoveFileAsync(documentId, fileId)).Result : DocumentSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == DocumentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status, ParishMessages.DocumentTitleExists);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDocumentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_DocumentCategory_Manage or Parish.usp_Document_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="existsMessage">The message of the -99 outcome: the category name or the document title exists.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(DocumentSaveStatus status, string existsMessage)
        {
            return status switch
            {
                DocumentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                DocumentSaveStatus.Exists => (ErrorCodes.Conflict, existsMessage),
                DocumentSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.DocumentCategoryInUse),
                DocumentSaveStatus.FeaturedLimit => (ErrorCodes.Conflict, ParishMessages.DocumentFeaturedLimit),
                DocumentSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentCategoryInvalid),
                DocumentSaveStatus.LanguageInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLanguageInvalid),
                DocumentSaveStatus.FilesDoNotFitMode => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFilesDoNotFitMode),
                DocumentSaveStatus.LastFile => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLastFile),
                DocumentSaveStatus.LinkPageInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkPageInvalid),
                DocumentSaveStatus.AudienceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentAudienceFamilyInvalid),
                DocumentSaveStatus.PersonalisedInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPersonalisedNeedsPdf),
                DocumentSaveStatus.OnlineFormNoField => (ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormNoField),
                DocumentSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        /// <summary>
        /// Recognises an uploaded document file by its first bytes and checks that they agree with its extension and that the access mode accepts it: PDF
        /// ("%PDF-"), PNG, JPEG, a zip package (DOCX, XLSX) or an OLE compound file (DOC, XLS). The content type the browser sent is never used.
        /// </summary>
        /// <param name="header">The first bytes of the file (DocumentLimits.SignatureLength, or fewer for a short file).</param>
        /// <param name="fileName">The client's file name, whose extension is checked.</param>
        /// <param name="accessMode">The access mode of the document (View Only accepts PDF, JPG and PNG; View And Download every accepted type; Link and Online Form none).</param>
        /// <returns>The stored extension (.jpeg becomes .jpg) and the media type, or empty texts and the catalog message of the refusal (answered 422).</returns>
        public static (string Extension, string ContentType, string? Refusal) ResolveFileType(byte[] header, string fileName, byte accessMode)
        {
            ArgumentNullException.ThrowIfNull(header);
            ReadOnlySpan<byte> bytes = header;
            bool isPdf = bytes.StartsWith(DocumentLimits.PdfSignature);
            bool isPng = bytes.StartsWith(DocumentLimits.PngSignature);
            bool isJpeg = bytes.StartsWith(DocumentLimits.JpegSignature);
            bool isZip = bytes.StartsWith(DocumentLimits.ZipSignature);
            bool isOle = bytes.StartsWith(DocumentLimits.OleSignature);
            string extension = Path.GetExtension(fileName ?? string.Empty);
            string? known = DocumentLimits.ViewAndDownloadExtensions.FirstOrDefault(accepted => string.Equals(accepted, extension, StringComparison.OrdinalIgnoreCase));
            known = known == DocumentLimits.JpegExtension ? DocumentLimits.JpgExtension : known;
            bool agrees = known switch
            {
                DocumentLimits.PdfExtension => isPdf,
                DocumentLimits.PngExtension => isPng,
                DocumentLimits.JpgExtension => isJpeg,
                DocumentLimits.DocxExtension or DocumentLimits.XlsxExtension => isZip,
                DocumentLimits.DocExtension or DocumentLimits.XlsExtension => isOle,
                _ => false
            };
            string? refusal = accessMode == DocumentLimits.AccessModeLink ? ParishMessages.DocumentFileNotAllowedForLink
                : accessMode == DocumentLimits.AccessModeOnlineForm ? ParishMessages.DocumentFileNotAllowedForOnlineForm
                : !isPdf && !isPng && !isJpeg && !isZip && !isOle ? ParishMessages.DocumentFileInvalid
                : known is null ? ParishMessages.DocumentFileTypeNotAllowed
                : !agrees ? ParishMessages.DocumentFileTypeMismatch
                : accessMode == DocumentLimits.AccessModeViewOnly && known is not (DocumentLimits.PdfExtension or DocumentLimits.JpgExtension or DocumentLimits.PngExtension) ? ParishMessages.DocumentViewOnlyFileTypeNotAllowed
                : null;
            string contentType = known switch
            {
                DocumentLimits.PdfExtension => DocumentLimits.PdfContentType,
                DocumentLimits.PngExtension => DocumentLimits.PngContentType,
                DocumentLimits.JpgExtension => DocumentLimits.JpegContentType,
                DocumentLimits.DocxExtension => DocumentLimits.DocxContentType,
                DocumentLimits.XlsxExtension => DocumentLimits.XlsxContentType,
                DocumentLimits.DocExtension => DocumentLimits.DocContentType,
                DocumentLimits.XlsExtension => DocumentLimits.XlsContentType,
                _ => string.Empty
            };
            return refusal is null ? (known!, contentType, null) : (string.Empty, string.Empty, refusal);
        }

        /// <summary>
        /// Checks the uploaded file of a personalised document (phase DC3): it must be a PDF whose form has at least one field. The file is read in memory
        /// only; a PDF that cannot be read is refused like one without fields.
        /// </summary>
        /// <param name="file">The uploaded file (its signature and extension were already checked).</param>
        /// <param name="extension">The stored extension chosen by ResolveFileType.</param>
        /// <returns>Null when the file fits, else the catalog message of the refusal (answered 422).</returns>
        public async Task<string?> CheckPersonalisedFileAsync(IFormFile file, string extension)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (!string.Equals(extension, DocumentLimits.PdfExtension, StringComparison.OrdinalIgnoreCase))
            {
                return ParishMessages.DocumentPersonalisedNeedsPdf;
            }

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer);
            try
            {
                return pdfFormFiller.ReadFields(buffer.ToArray()).Count > 0 ? null : ParishMessages.DocumentPersonalisedNoFields;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                AppLogger.LogWarning(logger, ex, ParishLogMessages.DocumentPdfUnreadable, 0);
                return ParishMessages.DocumentPdfUnreadable;
            }
        }

        #endregion Helpers
    }
}
