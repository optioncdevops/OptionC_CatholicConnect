namespace CatholicConnect.DPCommon.Application.Services.Circular
{
    /// <summary>
    /// Business-logic implementation of ICircularService for the DPCommon library (the Circulars feature shared by the Diocese and Parish portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Circulars pages of both portals: refuses a token of the other portal, reads the caller's Read/Write right on the portal's Circulars
    ///   feature (never from the request) and passes it to the procedure as @CanManage, sanitizes the content and clears the Parish portal's audience parishes and
    ///   acknowledgment, stores and removes the circular file and the attachments under the shared file root (folder Circulars/, server-chosen names, the type taken from the
    ///   bytes; a new circular file replaces the old one), serves a file only after the procedure said the circular is visible, records the acknowledgment of a parish
    ///   (Parish portal) and reads its report (Diocese portal manager), maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures. The
    ///   file type check (NewsService.ReadFileTypeAsync) is the shared helper of News.
    /// </summary>
    public class CircularService(ICircularRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CircularService> logger): ICircularService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the circulars the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Circulars page (server-side paging, search, sort and filters, the Pending Acknowledgment switch of the Parish portal).
        /// Request Flow: CircularController.GetCircularList() -> CircularService.GetListAsync() -> ICircularRepository.GetAccessRightAsync() and GetListAsync().
        /// Validation Details: CircularQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Reads the right on the feature (Read/Write sees every status of the own scope); passes the paging, search, sort and filters on as given.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of the other portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of CircularListResult.</returns>
        public async Task<ResultArgs> GetListAsync(CircularPortal portal, CircularQueryDTO query)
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
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    result.ResultData = await repository.GetListAsync(canManage, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularListFailed, userContext.DioceseId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one circular the caller may see with its parishes, roles, files and the acknowledgment.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page (the Acknowledge button of the Parish portal, the acknowledgment summary of the Diocese portal).
        /// Request Flow: CircularController.GetCircularById() -> CircularService.GetByIdAsync() -> ICircularRepository.GetAccessRightAsync() and GetByIdAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A circular of another scope, a deleted one, or one the caller may not see (status, dates, parishes, roles) answers NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the circular; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a CircularDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(CircularPortal portal, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var item = await repository.GetByIdAsync(canManage, id);
                    result.StatusCode = item is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = item is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = item;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories, the issuers, the languages, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: CircularController.GetCircularOptions() -> CircularService.GetOptionsAsync() -> ICircularRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls ICircularRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a CircularOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync(CircularPortal portal)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns at most 20 circulars of the caller's owner that the edited (or a new) circular can supersede.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Supersedes select of the form.
        /// Request Flow: CircularController.GetSupersedeOptions() -> CircularService.GetSupersedeOptionsAsync() -> ICircularRepository.GetAccessRightAsync() and
        /// GetSupersedeOptionsAsync().
        /// Validation Details: CircularSupersedeQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal.
        /// Business Logic: Only a caller with Read/Write gets rows (the procedure answers none otherwise); the circulars already superseded and those that supersede the edited
        /// one are left out.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetSupersedeOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the list; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The search and the circular being edited.</param>
        /// <returns>ResultArgs containing a list of CircularSupersedeOptionResult.</returns>
        public async Task<ResultArgs> GetSupersedeOptionsAsync(CircularPortal portal, CircularSupersedeQueryDTO query)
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
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    result.ResultData = await repository.GetSupersedeOptionsAsync(canManage, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the circular file (a PDF with its file name) of a circular the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Open Circular button of the view; the browser never receives a file path.
        /// Request Flow: CircularController.GetCircularFile() -> CircularService.GetCircularFileAsync() -> ICircularRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The procedure answers the stored file only for a visible circular; the file is read under the shared root's Circulars folder and answered with its
        /// original name, or the stored name when the original is empty (a download name is never empty); no file, a circular the caller may not see, or a missing file answers
        /// NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetStoredFileAsync() with CircularFileKind.CircularFile.
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetCircularFileAsync(CircularPortal portal, int circularId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var stored = await repository.GetStoredFileAsync(canManage, new CircularFileKeyDTO { CircularId = circularId, Kind = CircularFileKind.CircularFile });
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.CircularsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.CircularFileMissing, stored.StoredName, circularId);
                    }

                    if (stored is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = stored.ContentType,
                            FileName = string.Equals(stored.ContentType, DPCommonFilePaths.PdfContentType, StringComparison.OrdinalIgnoreCase) ? (string.IsNullOrWhiteSpace(stored.OriginalName) ? stored.StoredName : stored.OriginalName) : string.Empty
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularFileFailed, circularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns an attachment (a PDF with its file name, an image inline) of a circular the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Open or download an attachment from the view; the browser never receives a file path.
        /// Request Flow: CircularController.GetAttachment() -> CircularService.GetAttachmentAsync() -> ICircularRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for the circular file; a PDF is answered with its original name (or the stored name when the original is empty), an image inline.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetStoredFileAsync() with CircularFileKind.Attachment.
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(CircularPortal portal, int circularId, int fileId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var stored = await repository.GetStoredFileAsync(canManage, new CircularFileKeyDTO { CircularId = circularId, Kind = CircularFileKind.Attachment, FileId = fileId });
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.CircularsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.CircularFileMissing, stored.StoredName, circularId);
                    }

                    if (stored is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = stored.ContentType,
                            FileName = string.Equals(stored.ContentType, DPCommonFilePaths.PdfContentType, StringComparison.OrdinalIgnoreCase) ? (string.IsNullOrWhiteSpace(stored.OriginalName) ? stored.StoredName : stored.OriginalName) : string.Empty
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularFileFailed, circularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the acknowledgment report of a diocese circular (Diocese portal manager).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the summary tiles and the grid of the acknowledgment report page.
        /// Request Flow: CircularController.GetAcknowledgmentReport() -> CircularService.GetAcknowledgmentReportAsync() -> ICircularRepository.GetAccessRightAsync() and GetReportAsync().
        /// Validation Details: CircularAcknowledgmentQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the Diocese portal.
        /// Business Logic: Only the Diocese portal has the report and only a manager (Read/Write) reads it (Forbidden otherwise, before the data is read); a circular that is
        /// not a live diocese circular of the diocese requiring acknowledgment answers NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.GetReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the report; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The circular, the paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing a CircularAcknowledgmentReportResult.</returns>
        public async Task<ResultArgs> GetAcknowledgmentReportAsync(CircularPortal portal, CircularAcknowledgmentQueryDTO query)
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
                else if (portal != CircularPortal.Diocese || !PortalMatches(portal) || !await CanManageAsync(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var report = await repository.GetReportAsync(true, query);
                    result.StatusCode = report is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = report is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = report;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCircularReportFailed, query.CircularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a circular in the caller's scope; an empty number is assigned.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: CircularController.SaveCircular() -> CircularService.AddAsync() -> ICircularRepository.GetAccessRightAsync() and AddAsync().
        /// Validation Details: CircularDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: ApplyFormRules sanitizes the content and clears the Parish portal's audience parishes and acknowledgment; maps the procedure outcome (Created with the
        /// new id; Forbidden without Read/Write; UnprocessableEntity for the issuer, the language, the category, a role, the parishes, the circular to supersede, or a Published
        /// circular without its file: save it as a Draft, upload the file, then publish; Conflict for a used number).
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CircularPortal portal, CircularDTO input)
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
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    ApplyFormRules(portal, input);
                    bool canManage = await CanManageAsync(portal);
                    var saved = await repository.AddAsync(canManage, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.Forbidden, ErrorMessages.Forbidden);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCircularFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the circular file (a PDF) of an editable circular, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the circular file card on the edit form.
        /// Request Flow: CircularController.UploadCircularFile() -> CircularService.UploadCircularFileAsync() -> IFileHandlerService.SaveFileAsAsync() and ICircularRepository.AddFileAsync().
        /// Validation Details: CircularFileUploadDTOValidator ran before the action (a PDF by its bytes, at most 10 MB); the request must carry a user whose token belongs to the
        /// calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the signature and must be a PDF; nothing is written unless the circular is editable by the caller
        /// (IsEditable of ICircularRepository.GetByIdAsync); the file is stored under a server-chosen name before the save and removed again when the save is refused or fails;
        /// the file it replaced is removed after the save.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync(), ICircularRepository.GetByIdAsync() and ICircularRepository.AddFileAsync().
        /// Response Details: Created with "File Uploaded Successfully." and the file id; BadRequest (not a PDF); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        public async Task<ResultArgs> UploadCircularFileAsync(CircularPortal portal, CircularFileUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                var type = input.File is null ? null : await NewsService.ReadFileTypeAsync(input.File);
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else if (input.File is null || type is null || type.Value.ContentType != DPCommonFilePaths.PdfContentType)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.CircularFileInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.CircularId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.CircularsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.AddFileAsync(canManage, new CircularFileStoreDTO
                        {
                            CircularId = input.CircularId,
                            Kind = CircularFileKind.CircularFile,
                            OriginalName = Path.GetFileName(input.File.FileName),
                            StoredName = storedName,
                            ContentType = type.Value.ContentType,
                            SizeBytes = checked((int)input.File.Length)
                        });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, DPCommonMessages.NewsFileUploaded) : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadCircularFileFailed, input.CircularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Stores an attachment (a PDF, PNG or JPEG) of an editable circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the attachments card on the edit form.
        /// Request Flow: CircularController.UploadAttachment() -> CircularService.UploadAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and ICircularRepository.AddFileAsync().
        /// Validation Details: CircularAttachmentUploadDTOValidator ran before the action (a PDF, PNG or JPEG by its bytes, at most 10 MB); the request must carry a user whose
        /// token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the signature; nothing is written unless the circular is editable by the caller; the file is stored
        /// under a server-chosen name before the save and removed again when the circular already holds 10 attachments (BadRequest), the save is refused or fails.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync(), ICircularRepository.GetByIdAsync() and ICircularRepository.AddFileAsync().
        /// Response Details: Created with "File Uploaded Successfully." and the file id; BadRequest (type, or 10 attachments); UnAuthorized; Forbidden; NotFound;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        public async Task<ResultArgs> UploadAttachmentAsync(CircularPortal portal, CircularAttachmentUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                var type = input.File is null ? null : await NewsService.ReadFileTypeAsync(input.File);
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else if (input.File is null || type is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.CircularAttachmentInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.CircularId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.CircularsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.AddFileAsync(canManage, new CircularFileStoreDTO
                        {
                            CircularId = input.CircularId,
                            Kind = CircularFileKind.Attachment,
                            OriginalName = Path.GetFileName(input.File.FileName),
                            StoredName = storedName,
                            ContentType = type.Value.ContentType,
                            SizeBytes = checked((int)input.File.Length)
                        });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, DPCommonMessages.NewsFileUploaded) : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadCircularFileFailed, input.CircularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Records the acknowledgment of a diocese circular by the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acknowledge button of the view page (Parish portal).
        /// Request Flow: CircularController.AcknowledgeCircular() -> CircularService.AcknowledgeAsync() -> ICircularRepository.GetAccessRightAsync() and AcknowledgeAsync().
        /// Validation Details: CircularIdDTOValidator ran before the action; the request must carry a user whose token belongs to the Parish portal.
        /// Business Logic: Only the Parish portal acknowledges, and only a caller with Read/Write on its Circulars feature (Forbidden otherwise, before the data is touched); the
        /// procedure accepts a visible, Published diocese circular that requires acknowledgment once per parish; after the due date it is accepted and reported late.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.AcknowledgeAsync().
        /// Response Details: Success with "Acknowledged Successfully."; UnAuthorized; Forbidden; NotFound (not visible); Conflict "This Circular Is Already Acknowledged.";
        /// UnprocessableEntity "This Circular Cannot Be Acknowledged."; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AcknowledgeAsync(CircularPortal portal, CircularIdDTO input)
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
                else if (portal != CircularPortal.Parish || !PortalMatches(portal) || !await CanManageAsync(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.AcknowledgeAsync(true, input.Id);
                    (result.StatusCode, result.StatusMessage) = (CircularSaveStatus)saved.Result == CircularSaveStatus.Done
                        ? (ErrorCodes.Success, DPCommonMessages.CircularAcknowledged)
                        : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.AcknowledgeCircularFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a circular of the caller's scope; an empty number keeps the number.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: CircularController.UpdateCircular() -> CircularService.UpdateAsync() -> ICircularRepository.GetAccessRightAsync() and UpdateAsync().
        /// Validation Details: CircularUpdateDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for an add (ApplyFormRules); a circular of another scope, a diocese circular edited from the Parish portal, a deleted circular or a caller without
        /// Read/Write answers NotFound; a Published circular without its file, a refused list value or a supersede cycle answers UnprocessableEntity, a used number Conflict.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CircularPortal portal, CircularUpdateDTO input)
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
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    ApplyFormRules(portal, input);
                    bool canManage = await CanManageAsync(portal);
                    var saved = await repository.UpdateAsync(canManage, input);
                    (result.StatusCode, result.StatusMessage) = (CircularSaveStatus)saved.Result == CircularSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCircularFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Withdraws a Published circular or republishes a Withdrawn one of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw and Republish actions of the list and the view (each behind a ConfirmDialog).
        /// Request Flow: CircularController.SetCircularStatus() -> CircularService.SetStatusAsync() -> ICircularRepository.GetAccessRightAsync() and SetStatusAsync().
        /// Validation Details: CircularStatusDTOValidator ran before the action (status 2 or 3); the request must carry a user whose token belongs to the calling portal.
        /// Business Logic: The edit check of an update (NotFound otherwise); only Published to Withdrawn and Withdrawn to Published (UnprocessableEntity otherwise); a republish
        /// needs the circular file (UnprocessableEntity).
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.SetStatusAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The circular and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetStatusAsync(CircularPortal portal, CircularStatusDTO input)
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
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var saved = await repository.SetStatusAsync(canManage, input);
                    (result.StatusCode, result.StatusMessage) = (CircularSaveStatus)saved.Result == CircularSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((CircularSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetCircularStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a circular of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: CircularController.DeleteCircular() -> CircularService.DeleteAsync() -> ICircularRepository.GetAccessRightAsync() and DeleteAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A soft delete; the files and the acknowledgments of the circular stay (files are deleted only after a remove or a replace). A circular of another
        /// scope answers NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(CircularPortal portal, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var deleted = await repository.DeleteAsync(canManage, id);
                    bool done = (CircularSaveStatus)deleted.Result == CircularSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCircularFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the circular file of an editable Draft circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the circular file card on the edit form.
        /// Request Flow: CircularController.DeleteCircularFile() -> CircularService.DeleteCircularFileAsync() -> ICircularRepository.RemoveFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Deletes the row (hard delete) and then its file; the circular file of a Published or Withdrawn circular stays (UnprocessableEntity: upload a
        /// replacement instead); a circular that is not editable or has no file answers NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.RemoveFileAsync() with CircularFileKind.CircularFile.
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCircularFileAsync(CircularPortal portal, int circularId)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var removed = await repository.RemoveFileAsync(canManage, new CircularFileKeyDTO { CircularId = circularId, Kind = CircularFileKind.CircularFile });
                    var status = (CircularSaveStatus)removed.Result;
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        CircularSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CircularSaveStatus.FileRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularPublishedFileRequired),
                        CircularSaveStatus.NotFound or CircularSaveStatus.StatusChangeInvalid or CircularSaveStatus.NotAcknowledgeable or CircularSaveStatus.AlreadyAcknowledged
                            or CircularSaveStatus.NumberUsed or CircularSaveStatus.TooManyAttachments or CircularSaveStatus.ParishInvalid or CircularSaveStatus.RoleInvalid
                            or CircularSaveStatus.CategoryInvalid or CircularSaveStatus.SupersedesInvalid or CircularSaveStatus.LanguageInvalid or CircularSaveStatus.IssuerInvalid => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                    staleFile = status == CircularSaveStatus.Done ? removed.StoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCircularFileFailed, circularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Removes an attachment of an editable circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the edit form.
        /// Request Flow: CircularController.DeleteAttachment() -> CircularService.DeleteAttachmentAsync() -> ICircularRepository.RemoveFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Deletes the row (hard delete) and then its file; an attachment of another circular or a circular that is not editable answers NotFound.
        /// Repository Interaction: Calls ICircularRepository.GetAccessRightAsync() and ICircularRepository.RemoveFileAsync() with CircularFileKind.Attachment.
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="circularId">The circular.</param>
        /// <param name="fileId">The attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAttachmentAsync(CircularPortal portal, int circularId, int fileId)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!PortalMatches(portal))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var removed = await repository.RemoveFileAsync(canManage, new CircularFileKeyDTO { CircularId = circularId, Kind = CircularFileKind.Attachment, FileId = fileId });
                    bool done = (CircularSaveStatus)removed.Result == CircularSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.StoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCircularFileFailed, circularId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Reads whether the signed-in user holds Read/Write on the Circulars feature of the portal (fresh from the database, never from the request).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>True for Read/Write.</returns>
        public async Task<bool> CanManageAsync(CircularPortal portal)
        {
            return await repository.GetAccessRightAsync(portal) == NewsLimits.ReadWriteAccessRight;
        }

        /// <summary>
        /// Tells whether the signed-in user's token belongs to the calling portal: a Diocese portal token carries no parish, a Parish portal token carries one. All the services
        /// share one token issuer, so a token of the other portal could otherwise reach this portal's API and be scoped and checked as the wrong portal.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller.</param>
        /// <returns>True when the token belongs to the portal.</returns>
        public bool PortalMatches(CircularPortal portal)
        {
            return portal == CircularPortal.Parish ? userContext.ParishId > 0 : userContext.ParishId <= 0;
        }

        /// <summary>
        /// Prepares a validated form for the save: the content is sanitized (ConversionHelper.ToSafeRichText); the Parish portal's AllParishes, parishes and acknowledgment are
        /// cleared (a parish circular reaches its own parish and is never acknowledged); a due date without the acknowledgment is cleared (the procedure stores them the same way).
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <param name="input">The form, changed in place.</param>
        public static void ApplyFormRules(CircularPortal portal, CircularDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            input.Content = ConversionHelper.ToSafeRichText(input.Content);
            if (portal == CircularPortal.Parish)
            {
                input.AllParishes = false;
                input.ParishIds = [];
                input.IsAcknowledgmentRequired = false;
            }

            if (!input.IsAcknowledgmentRequired)
            {
                input.AcknowledgmentDueDate = null;
            }
        }

        /// <summary>
        /// Removes a circular file that no row points at any more (a replaced or removed circular file, a removed attachment, or the new file of a refused or failed save); a
        /// failure is logged and never changes the answer.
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
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.CircularsFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.CircularFileCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of dbo.usp_Circular_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="notFoundCode">The status code of NotFound (Forbidden for an insert: the caller may not manage; NotFound otherwise).</param>
        /// <param name="notFoundMessage">The message of NotFound.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CircularSaveStatus status, int notFoundCode, string notFoundMessage)
        {
            return status switch
            {
                CircularSaveStatus.IssuerInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularIssuerInvalid),
                CircularSaveStatus.LanguageInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularLanguageInvalid),
                CircularSaveStatus.SupersedesInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularSupersedesInvalid),
                CircularSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid),
                CircularSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid),
                CircularSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid),
                CircularSaveStatus.TooManyAttachments => (ErrorCodes.BadRequest, DPCommonMessages.CircularTooManyAttachments),
                CircularSaveStatus.FileRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularFileRequiredToPublish),
                CircularSaveStatus.NumberUsed => (ErrorCodes.Conflict, DPCommonMessages.CircularNumberUsed),
                CircularSaveStatus.AlreadyAcknowledged => (ErrorCodes.Conflict, DPCommonMessages.CircularAlreadyAcknowledged),
                CircularSaveStatus.NotAcknowledgeable => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularNotAcknowledgeable),
                CircularSaveStatus.StatusChangeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CircularStatusChangeInvalid),
                CircularSaveStatus.NotFound => (notFoundCode, notFoundMessage),
                CircularSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
