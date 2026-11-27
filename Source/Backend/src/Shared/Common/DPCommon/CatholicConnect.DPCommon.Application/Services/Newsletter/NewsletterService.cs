namespace CatholicConnect.DPCommon.Application.Services.Newsletter
{
    /// <summary>
    /// Business-logic implementation of INewsletterService for the DPCommon library (the Newsletter feature shared by the Diocese and Parish portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Newsletter pages of both portals: refuses a token of the other portal, reads the caller's Read/Write right on the portal's
    ///   Newsletter feature (never from the request) and passes it to the procedure as @CanManage, clears the Parish portal's audience parishes and the external link of a File
    ///   newsletter, stores and removes the cover and the issue file under the shared file root (folder Newsletters/, server-chosen names, the type taken from the bytes; a new
    ///   issue file replaces the old one), serves a file only after the procedure said the newsletter is visible, maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures. The file type check (NewsService.ReadFileTypeAsync) is the shared helper of News.
    /// </summary>
    public class NewsletterService(INewsletterRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<NewsletterService> logger): INewsletterService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the newsletters the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the archive grid and the Current Issues strip of the Newsletter page (server-side paging, search, sort and filters).
        /// Request Flow: NewsletterController.GetNewsletterList() -> NewsletterService.GetListAsync() -> INewsletterRepository.GetAccessRightAsync() and GetListAsync().
        /// Validation Details: NewsletterQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Reads the right on the feature (Read/Write sees every status of the own scope); passes the paging, search, sort and filters on as given.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of the other portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of NewsletterListResult.</returns>
        public async Task<ResultArgs> GetListAsync(NewsletterPortal portal, NewsletterQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsletterListFailed, userContext.DioceseId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one newsletter the caller may see with its parishes, roles and issue file.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: NewsletterController.GetNewsletterById() -> NewsletterService.GetByIdAsync() -> INewsletterRepository.GetAccessRightAsync() and GetByIdAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A newsletter of another scope, a deleted one, or one the caller may not see (status, dates, parishes, roles) answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the newsletter; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a NewsletterDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(NewsletterPortal portal, int id)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsletterFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the publications, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Publication filter of the list.
        /// Request Flow: NewsletterController.GetNewsletterOptions() -> NewsletterService.GetOptionsAsync() -> INewsletterRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls INewsletterRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a NewsletterOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync(NewsletterPortal portal)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsletterOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cover of a newsletter the caller may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the cover (the list thumbnail, the Current Issues tile and the view); the browser never receives a file path.
        /// Request Flow: NewsletterController.GetCover() -> NewsletterService.GetCoverAsync() -> INewsletterRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The procedure answers the stored cover only for a visible newsletter; the file is read under the shared root's Newsletters folder; no cover, a
        /// newsletter the caller may not see, or a missing file answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.GetStoredFileAsync() with no kind.
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg, shown inline); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetCoverAsync(NewsletterPortal portal, int newsletterId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, newsletterId, null);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.NewslettersFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.NewsletterFileMissing, stored.StoredName, newsletterId);
                    }

                    result.StatusCode = stored is null || content is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = stored is null || content is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = stored is null || content is null ? null : new FileDownloadResult { Content = content, ContentType = stored.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsletterFileFailed, newsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the issue file of a newsletter the caller may see (a PDF with its file name, an image inline).
        /// </summary>
        /// <remarks>
        /// Purpose: The Open button of a File newsletter; the browser never receives a file path.
        /// Request Flow: NewsletterController.GetIssueFile() -> NewsletterService.GetIssueFileAsync() -> INewsletterRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for the cover; a PDF is answered with its original name, or the stored name when the original is empty (a download name is never empty), an
        /// image inline. A migrated Parish newsletter is served from the same folder once copy-legacy-newsletters.ps1 has copied its bytes.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.GetStoredFileAsync() with NewsletterFileKind.IssueFile.
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetIssueFileAsync(NewsletterPortal portal, int newsletterId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, newsletterId, NewsletterFileKind.IssueFile);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.NewslettersFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.NewsletterFileMissing, stored.StoredName, newsletterId);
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsletterFileFailed, newsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter in the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: NewsletterController.SaveNewsletter() -> NewsletterService.AddAsync() -> INewsletterRepository.GetAccessRightAsync() and AddAsync().
        /// Validation Details: NewsletterDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: ApplyFormRules clears the Parish portal's audience parishes and the external link of a File newsletter; maps the procedure outcome (Created with the
        /// new id; Forbidden without Read/Write; UnprocessableEntity for the publication, a role, the parishes, or a Published File newsletter without its file: save it as a
        /// Draft, upload the file, then publish).
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(NewsletterPortal portal, NewsletterDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((NewsletterSaveStatus)saved.Result, ErrorCodes.Forbidden, ErrorMessages.Forbidden);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveNewsletterFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the cover of an editable newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Cover button of the edit form.
        /// Request Flow: NewsletterController.UploadCover() -> NewsletterService.UploadCoverAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsletterRepository.SetCoverAsync().
        /// Validation Details: NewsletterCoverUploadDTOValidator ran before the action (a PNG or JPEG by its bytes, at most 5 MB); the request must carry a user whose token
        /// belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the file's signature (never from the client); nothing is written unless the newsletter is editable by the
        /// caller (IsEditable of INewsletterRepository.GetByIdAsync); the file is stored under a server-chosen name in the Newsletters folder before the save; the previous cover
        /// is removed after the save, the new file when the save is refused or fails.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync(), INewsletterRepository.GetByIdAsync() and INewsletterRepository.SetCoverAsync().
        /// Response Details: Success with "Cover Uploaded Successfully."; BadRequest (not a PNG or JPEG); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadCoverAsync(NewsletterPortal portal, NewsletterCoverUploadDTO input)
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
                else if (input.File is null || type is null || type.Value.ContentType == DPCommonFilePaths.PdfContentType)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.NewsletterCoverInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.NewsletterId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.NewslettersFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.SetCoverAsync(canManage, new NewsletterFileStoreDTO { NewsletterId = input.NewsletterId, OriginalName = Path.GetFileName(input.File.FileName), StoredName = storedName });
                        bool done = (NewsletterSaveStatus)saved.Result == NewsletterSaveStatus.Done;
                        result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                        result.StatusMessage = done ? DPCommonMessages.NewsletterCoverUploaded : ErrorMessages.NoRecordFound;
                        staleFile = done ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetNewsletterCoverFailed, input.NewsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Stores the issue file of an editable newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the issue file card on the edit form.
        /// Request Flow: NewsletterController.UploadIssueFile() -> NewsletterService.UploadIssueFileAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsletterRepository.AddFileAsync().
        /// Validation Details: NewsletterIssueFileUploadDTOValidator ran before the action (a PDF, PNG or JPEG by its bytes, at most 10 MB); the request must carry a user whose
        /// token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the signature; nothing is written unless the newsletter is editable by the caller (IsEditable of
        /// INewsletterRepository.GetByIdAsync); the file is stored under a server-chosen name before the save and removed again when the save is refused or fails; the file it
        /// replaced is removed after the save.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync(), INewsletterRepository.GetByIdAsync() and INewsletterRepository.AddFileAsync().
        /// Response Details: Created with "File Uploaded Successfully." and the file id; BadRequest (type); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        public async Task<ResultArgs> UploadIssueFileAsync(NewsletterPortal portal, NewsletterIssueFileUploadDTO input)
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
                    result.StatusMessage = DPCommonMessages.NewsletterFileInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.NewsletterId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.NewslettersFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.AddFileAsync(canManage, new NewsletterFileStoreDTO
                        {
                            NewsletterId = input.NewsletterId,
                            OriginalName = Path.GetFileName(input.File.FileName),
                            StoredName = storedName,
                            ContentType = type.Value.ContentType,
                            SizeBytes = checked((int)input.File.Length)
                        });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, DPCommonMessages.NewsFileUploaded) : MapRefusal((NewsletterSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadNewsletterFileFailed, input.NewsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: NewsletterController.UpdateNewsletter() -> NewsletterService.UpdateAsync() -> INewsletterRepository.GetAccessRightAsync() and UpdateAsync().
        /// Validation Details: NewsletterUpdateDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for an add (ApplyFormRules); a newsletter of another scope, a diocese newsletter edited from the Parish portal, a deleted newsletter or a caller
        /// without Read/Write answers NotFound; a Published File newsletter without its file answers UnprocessableEntity.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(NewsletterPortal portal, NewsletterUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (NewsletterSaveStatus)saved.Result == NewsletterSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((NewsletterSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateNewsletterFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a newsletter of the caller's scope the current issue of its publication, or not current.
        /// </summary>
        /// <remarks>
        /// Purpose: The Current Issue switch of the list and the view.
        /// Request Flow: NewsletterController.SetCurrentNewsletter() -> NewsletterService.SetCurrentAsync() -> INewsletterRepository.GetAccessRightAsync() and SetCurrentAsync().
        /// Validation Details: NewsletterCurrentDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: At most one current issue per publication and owner: setting it clears the other one in the same transaction; a newsletter the caller may not change
        /// answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.SetCurrentAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetCurrentAsync(NewsletterPortal portal, NewsletterCurrentDTO input)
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
                    var saved = await repository.SetCurrentAsync(canManage, input);
                    bool done = (NewsletterSaveStatus)saved.Result == NewsletterSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetCurrentNewsletterFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a newsletter of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: NewsletterController.DeleteNewsletter() -> NewsletterService.DeleteAsync() -> INewsletterRepository.GetAccessRightAsync() and DeleteAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A soft delete; the files of the newsletter stay in the folder (files are deleted only after a remove or a replace). A newsletter of another scope
        /// answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(NewsletterPortal portal, int id)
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
                    bool done = (NewsletterSaveStatus)deleted.Result == NewsletterSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteNewsletterFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the cover of an editable newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Cover button of the edit form.
        /// Request Flow: NewsletterController.RemoveCover() -> NewsletterService.RemoveCoverAsync() -> INewsletterRepository.SetCoverAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Clears the cover of the row and removes its file; a newsletter without a cover or not editable answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.SetCoverAsync() with no names.
        /// Response Details: Success with "Cover Removed Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveCoverAsync(NewsletterPortal portal, int newsletterId)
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
                    var removed = await repository.SetCoverAsync(canManage, new NewsletterFileStoreDTO { NewsletterId = newsletterId });
                    bool done = (NewsletterSaveStatus)removed.Result == NewsletterSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.NewsletterCoverRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousStoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetNewsletterCoverFailed, newsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Removes the issue file of an editable newsletter that is not a Published File newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the issue file card on the edit form.
        /// Request Flow: NewsletterController.DeleteIssueFile() -> NewsletterService.DeleteIssueFileAsync() -> INewsletterRepository.RemoveFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Deletes the row (hard delete) and then its file; a Published File newsletter keeps its file (UnprocessableEntity: upload a replacement instead); a
        /// newsletter that is not editable or has no file answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetAccessRightAsync() and INewsletterRepository.RemoveFileAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteIssueFileAsync(NewsletterPortal portal, int newsletterId)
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
                    var removed = await repository.RemoveFileAsync(canManage, newsletterId);
                    var status = (NewsletterSaveStatus)removed.Result;
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        NewsletterSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        NewsletterSaveStatus.FileRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsletterPublishedFileRequired),
                        NewsletterSaveStatus.NotFound or NewsletterSaveStatus.ParishInvalid or NewsletterSaveStatus.RoleInvalid or NewsletterSaveStatus.PublicationInvalid => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                    staleFile = status == NewsletterSaveStatus.Done ? removed.StoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteNewsletterFileFailed, newsletterId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Reads whether the signed-in user holds Read/Write on the Newsletter feature of the portal (fresh from the database, never from the request).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>True for Read/Write.</returns>
        public async Task<bool> CanManageAsync(NewsletterPortal portal)
        {
            return await repository.GetAccessRightAsync(portal) == NewsLimits.ReadWriteAccessRight;
        }

        /// <summary>
        /// Tells whether the signed-in user's token belongs to the calling portal: a Diocese portal token carries no parish, a Parish portal token carries one. All the services
        /// share one token issuer, so a token of the other portal could otherwise reach this portal's API and be scoped and checked as the wrong portal.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller.</param>
        /// <returns>True when the token belongs to the portal.</returns>
        public bool PortalMatches(NewsletterPortal portal)
        {
            return portal == NewsletterPortal.Parish ? userContext.ParishId > 0 : userContext.ParishId <= 0;
        }

        /// <summary>
        /// Prepares a validated form for the save: the Parish portal's AllParishes and parishes are cleared; the external link of a File newsletter is cleared (the form may still
        /// carry it; the procedure stores it NULL as well).
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <param name="input">The form, changed in place.</param>
        public static void ApplyFormRules(NewsletterPortal portal, NewsletterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (portal == NewsletterPortal.Parish)
            {
                input.AllParishes = false;
                input.ParishIds = [];
            }

            if (input.SourceType == NewsletterLimits.SourceTypeFile)
            {
                input.ExternalUrl = null;
            }
        }

        /// <summary>
        /// Removes a newsletter file that no row points at any more (a replaced or removed cover, a replaced or removed issue file, or the new file of a refused or failed save);
        /// a failure is logged and never changes the answer.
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
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.NewslettersFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.NewsletterFileCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of dbo.usp_Newsletter_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="notFoundCode">The status code of NotFound (Forbidden for an insert: the caller may not manage; NotFound otherwise).</param>
        /// <param name="notFoundMessage">The message of NotFound.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(NewsletterSaveStatus status, int notFoundCode, string notFoundMessage)
        {
            return status switch
            {
                NewsletterSaveStatus.PublicationInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsletterPublicationInvalid),
                NewsletterSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid),
                NewsletterSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid),
                NewsletterSaveStatus.FileRequired => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsletterFileRequiredToPublish),
                NewsletterSaveStatus.NotFound => (notFoundCode, notFoundMessage),
                NewsletterSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
