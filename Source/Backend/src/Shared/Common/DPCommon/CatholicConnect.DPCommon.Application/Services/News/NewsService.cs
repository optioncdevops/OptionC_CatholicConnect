namespace CatholicConnect.DPCommon.Application.Services.News
{
    /// <summary>
    /// Business-logic implementation of INewsService for the DPCommon library (the News feature shared by the Diocese and Parish portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the News pages of both portals: reads the caller's Read/Write right on the portal's News feature (never from the request) and
    ///   passes it to the procedure as @CanManage, sanitizes the rich text, stores and removes the banner, gallery and attachment files under the shared file root (folder
    ///   News/, server-chosen names, the type taken from the bytes), serves a file only after the procedure said the item is visible, maps the typed procedure outcomes to
    ///   catalog messages and explicit status codes, and logs failures.
    /// </summary>
    public class NewsService(INewsRepository repository, IFileHandlerService fileHandler, ISmtpMailService mailService, UserContextData userContext, ILogger<NewsService> logger): INewsService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the News page (server-side paging, search, sort and filters).
        /// Request Flow: NewsController.GetNewsList() -> NewsService.GetListAsync() -> INewsRepository.GetAccessRightAsync() and GetListAsync().
        /// Validation Details: NewsQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Reads the right on the feature (Read/Write sees every status of the own scope); passes the paging, search, sort and filters on as given.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of the other portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of NewsListResult.</returns>
        public async Task<ResultArgs> GetListAsync(NewsPortal portal, NewsQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsListFailed, userContext.DioceseId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one item the caller may see with its parishes, roles, tags and files.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: NewsController.GetNewsById() -> NewsService.GetByIdAsync() -> INewsRepository.GetAccessRightAsync() and GetByIdAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: An item of another scope, a deleted one, or one the caller may not see (status, dates, parishes, roles) answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the item; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a NewsDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(NewsPortal portal, int id)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: NewsController.GetNewsOptions() -> NewsService.GetOptionsAsync() -> INewsRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls INewsRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a NewsOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync(NewsPortal portal)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the banner of an item the caller may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banner; the browser never receives a file path.
        /// Request Flow: NewsController.GetBanner() -> NewsService.GetBannerAsync() -> INewsRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The procedure answers the stored banner only for a visible item; the file is read under the shared root's News folder; no banner, an item the
        /// caller may not see, or a missing file answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.GetStoredFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg, shown inline); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetBannerAsync(NewsPortal portal, int newsId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, newsId, null);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.NewsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.NewsFileMissing, stored.StoredName, newsId);
                    }

                    result.StatusCode = stored is null || content is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = stored is null || content is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = stored is null || content is null ? null : new FileDownloadResult { Content = content, ContentType = stored.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsFileFailed, newsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a gallery image or attachment of an item the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a gallery image or download an attachment; the browser never receives a file path.
        /// Request Flow: NewsController.GetFile() -> NewsService.GetFileAsync() -> INewsRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for the banner; a PDF attachment is answered with its original name (download), an image inline.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.GetStoredFileAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetFileAsync(NewsPortal portal, int newsId, int fileId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, newsId, fileId);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.NewsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.NewsFileMissing, stored.StoredName, newsId);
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetNewsFileFailed, newsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item in the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: NewsController.SaveNews() -> NewsService.AddAsync() -> INewsRepository.GetAccessRightAsync() and AddAsync().
        /// Validation Details: NewsDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The description is sanitized (ConversionHelper.ToSafeRichText) before it is saved; the Parish portal's AllParishes and parishes are ignored
        /// (cleared here, ignored by the procedure too); maps the procedure outcome (Created with the new id; Forbidden without Read/Write; UnprocessableEntity for the
        /// category, the type, a role or the parishes). After a save, INewsRepository.SendCategoryAlertAsync() adds the in-app notifications of the users who follow the
        /// category (only for a published, live item) and each user it returns gets the alert mail through ISmtpMailService; an alert failure is logged and never undoes
        /// or changes the answer of the save.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync(), INewsRepository.AddAsync() and INewsRepository.SendCategoryAlertAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(NewsPortal portal, NewsDTO input)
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
                    input.Description = ConversionHelper.ToSafeRichText(input.Description) ?? string.Empty;
                    if (portal == NewsPortal.Parish)
                    {
                        input.AllParishes = false;
                        input.ParishIds = [];
                    }

                    bool canManage = await CanManageAsync(portal);
                    var saved = await repository.AddAsync(canManage, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((NewsSaveStatus)saved.Result, ErrorCodes.Forbidden, ErrorMessages.Forbidden);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                    if (saved.Result > 0)
                    {
                        try
                        {
                            var recipients = await repository.SendCategoryAlertAsync(saved.Result);
                            string subject = DPCommonMessages.NewsAlertMailSubjectPrefix + input.Title;
                            foreach (var recipient in recipients)
                            {
                                await mailService.SendMailAsync(subject, MailContents.NewsCategoryAlert(recipient.FirstName, input.Title, input.ShortDescription), recipient.Email);
                            }
                        }
                        catch (Exception alertEx)
                        {
                            AppLogger.LogError(logger, alertEx, DPCommonLogMessages.SendNewsAlertFailed, saved.Result, userContext.UserId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveNewsFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the banner of an editable item, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Banner button of the edit form.
        /// Request Flow: NewsController.UploadBanner() -> NewsService.UploadBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsRepository.SetBannerAsync().
        /// Validation Details: NewsBannerUploadDTOValidator ran before the action (a PNG or JPEG by its bytes, at most 5 MB); the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the file's signature (never from the client); nothing is written unless the item is editable by the
        /// caller (IsEditable of INewsRepository.GetByIdAsync); the file is stored under a server-chosen name in the News folder before the save; the previous banner is removed after the save, the new file when the item is not editable or the save fails.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync(), INewsRepository.GetByIdAsync() and INewsRepository.SetBannerAsync().
        /// Response Details: Success with "Banner Uploaded Successfully."; BadRequest (not a PNG or JPEG); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The item and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadBannerAsync(NewsPortal portal, NewsBannerUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                var type = input.File is null ? null : await ReadFileTypeAsync(input.File);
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
                    result.StatusMessage = DPCommonMessages.NewsImageInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.NewsId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.NewsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.SetBannerAsync(canManage, new NewsFileStoreDTO { NewsId = input.NewsId, OriginalName = Path.GetFileName(input.File.FileName), StoredName = storedName });
                        bool done = (NewsSaveStatus)saved.Result == NewsSaveStatus.Done;
                        result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                        result.StatusMessage = done ? DPCommonMessages.NewsBannerUploaded : ErrorMessages.NoRecordFound;
                        staleFile = done ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetNewsBannerFailed, input.NewsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Stores a gallery image or attachment of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload buttons of the gallery and the attachments on the edit form.
        /// Request Flow: NewsController.UploadFile() -> NewsService.UploadFileAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsRepository.AddFileAsync().
        /// Validation Details: NewsFileUploadDTOValidator ran before the action (kind 1: PNG or JPEG of at most 5 MB; kind 2: PDF of at most 10 MB; by the bytes); the
        /// request must carry a user.
        /// Business Logic: The extension and the content type come from the signature and must match the kind; nothing is written unless the item is editable by the caller
        /// (IsEditable of INewsRepository.GetByIdAsync); the file is stored under a server-chosen name before the save and removed again when the item is not editable, the kind is full or the save fails.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync(), INewsRepository.GetByIdAsync() and INewsRepository.AddFileAsync().
        /// Response Details: Created with "File Uploaded Successfully." and the file id; BadRequest (type, or the kind is full); UnAuthorized; NotFound; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The item, the kind and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        public async Task<ResultArgs> UploadFileAsync(NewsPortal portal, NewsFileUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                var type = input.File is null ? null : await ReadFileTypeAsync(input.File);
                bool attachment = input.Kind == (int)NewsFileKind.Attachment;
                bool typeMatches = type is not null && (attachment ? type.Value.ContentType == DPCommonFilePaths.PdfContentType : type.Value.ContentType != DPCommonFilePaths.PdfContentType);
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
                else if (input.File is null || type is null || !typeMatches)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = attachment ? DPCommonMessages.NewsAttachmentInvalidType : DPCommonMessages.NewsImageInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.NewsId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.NewsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.AddFileAsync(canManage, new NewsFileStoreDTO
                        {
                            NewsId = input.NewsId,
                            Kind = input.Kind,
                            OriginalName = Path.GetFileName(input.File.FileName),
                            StoredName = storedName,
                            ContentType = type.Value.ContentType,
                            SizeBytes = checked((int)input.File.Length)
                        });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, DPCommonMessages.NewsFileUploaded) : MapRefusal((NewsSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadNewsFileFailed, input.NewsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Converts a finished, published event of the caller's scope into a draft news item of the scope, or answers the news item made from the event earlier.
        /// </summary>
        /// <remarks>
        /// Purpose: The Convert button of the Convert To News dialog (events list and event view page).
        /// Request Flow: NewsController.ConvertEventToNews() -> NewsService.ConvertEventAsync() -> INewsRepository.ConvertEventAsync(), GetSourceFilesAsync(), SetBannerAsync()
        /// and AddFileAsync(), IFileHandlerService.GetFileAsync() and SaveUniqueFileAsync().
        /// Validation Details: NewsConvertEventDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The caller needs Read/Write on both the News and the Events feature of the portal (read fresh from the database). The procedure creates the draft
        /// item from the event in one transaction (the event is never changed; an event already converted answers its existing item). The event's banner, gallery images
        /// and flyer are then copied: each file is read from the Events folder and written under a new server-chosen name in the News folder (never moved, so the event
        /// keeps its files), then registered as the news banner, a gallery image or (a PDF) an attachment. A file that is missing, larger than the news limit or refused
        /// (the gallery is full) is skipped and its copy removed; a copy failure is logged and never undoes the conversion.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync(), GetEventAccessRightAsync(), ConvertEventAsync(), GetSourceFilesAsync(), SetBannerAsync() and AddFileAsync().
        /// Response Details: Created with "Converted To News Successfully." (or the variant that says some files were not copied) and the new news id; Conflict with "This
        /// Event Was Already Converted To News." and the existing news id; UnprocessableEntity (not published, not finished, category); NotFound; UnAuthorized; Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event and the news category.</param>
        /// <returns>ResultArgs with the outcome and the news item identifier.</returns>
        public async Task<ResultArgs> ConvertEventAsync(NewsPortal portal, NewsConvertEventDTO input)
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
                else if (!await CanManageAsync(portal) || await repository.GetEventAccessRightAsync(portal) != NewsLimits.ReadWriteAccessRight)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var converted = await repository.ConvertEventAsync(true, input);
                    var status = (NewsSaveStatus)converted.Result;
                    if (status == NewsSaveStatus.Done && converted.NewsId is int newsId)
                    {
                        int skipped = 0;
                        var files = await repository.GetSourceFilesAsync(true, newsId);
                        foreach (var file in files)
                        {
                            string? copied = null;
                            try
                            {
                                byte[]? content = await fileHandler.GetFileAsync(DPCommonFilePaths.EventsFolder, file.StoredName);
                                bool banner = file.Kind == NewsLimits.SourceBannerKind;
                                bool attachment = !banner && file.ContentType == DPCommonFilePaths.PdfContentType;
                                if (content is null || content.Length > (attachment ? NewsLimits.MaxAttachmentBytes : NewsLimits.MaxImageBytes))
                                {
                                    skipped++;
                                    continue;
                                }

                                using (var stream = new MemoryStream(content))
                                {
                                    copied = Path.GetFileName(await fileHandler.SaveUniqueFileAsync(stream, DPCommonFilePaths.NewsFolder, null, Path.GetExtension(file.StoredName)));
                                }

                                var store = new NewsFileStoreDTO
                                {
                                    NewsId = newsId,
                                    Kind = (int)(attachment ? NewsFileKind.Attachment : NewsFileKind.Image),
                                    OriginalName = file.OriginalName ?? file.StoredName,
                                    StoredName = copied,
                                    ContentType = file.ContentType,
                                    SizeBytes = content.Length
                                };
                                bool saved = banner ? (NewsSaveStatus)(await repository.SetBannerAsync(true, store)).Result == NewsSaveStatus.Done : (await repository.AddFileAsync(true, store)).Result > 0;
                                if (!saved)
                                {
                                    skipped++;
                                    RemoveStaleFile(copied);
                                }
                            }
                            catch (Exception ex)
                            {
                                skipped++;
                                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.NewsConversionFileCopyFailed, file.StoredName, newsId);
                                RemoveStaleFile(copied);
                            }
                        }

                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = skipped == 0 ? DPCommonMessages.NewsConvertedFromEvent : DPCommonMessages.NewsConvertedFilesSkipped;
                        result.ResultData = newsId;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal(status, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = status == NewsSaveStatus.AlreadyConverted ? converted.NewsId : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.ConvertEventToNewsFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: NewsController.UpdateNews() -> NewsService.UpdateAsync() -> INewsRepository.GetAccessRightAsync() and UpdateAsync().
        /// Validation Details: NewsUpdateDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for an add (sanitized description, the Parish portal's audience parishes ignored); an item of another scope, a diocese item edited from the
        /// Parish portal, a deleted item or a caller without Read/Write answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(NewsPortal portal, NewsUpdateDTO input)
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
                    input.Description = ConversionHelper.ToSafeRichText(input.Description) ?? string.Empty;
                    if (portal == NewsPortal.Parish)
                    {
                        input.AllParishes = false;
                        input.ParishIds = [];
                    }

                    bool canManage = await CanManageAsync(portal);
                    var saved = await repository.UpdateAsync(canManage, input);
                    (result.StatusCode, result.StatusMessage) = (NewsSaveStatus)saved.Result == NewsSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((NewsSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateNewsFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an item of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: NewsController.DeleteNews() -> NewsService.DeleteAsync() -> INewsRepository.GetAccessRightAsync() and DeleteAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A soft delete; the files of the item stay in the folder (the contract deletes files only after a remove or a replace). An item of another scope answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(NewsPortal portal, int id)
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
                    bool done = (NewsSaveStatus)deleted.Result == NewsSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteNewsFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the banner of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner button of the edit form.
        /// Request Flow: NewsController.RemoveBanner() -> NewsService.RemoveBannerAsync() -> INewsRepository.SetBannerAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Clears the banner of the row and removes its file; an item without a banner or not editable answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.SetBannerAsync() with no names.
        /// Response Details: Success with "Banner Removed Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveBannerAsync(NewsPortal portal, int newsId)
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
                    var removed = await repository.SetBannerAsync(canManage, new NewsFileStoreDTO { NewsId = newsId });
                    bool done = (NewsSaveStatus)removed.Result == NewsSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.NewsBannerRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousStoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetNewsBannerFailed, newsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Removes a gallery image or attachment of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: NewsController.DeleteFile() -> NewsService.DeleteFileAsync() -> INewsRepository.RemoveFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Deletes the row (hard delete) and then its file; a file of another item or an item that is not editable answers NotFound.
        /// Repository Interaction: Calls INewsRepository.GetAccessRightAsync() and INewsRepository.RemoveFileAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteFileAsync(NewsPortal portal, int newsId, int fileId)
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
                    var removed = await repository.RemoveFileAsync(canManage, newsId, fileId);
                    bool done = (NewsSaveStatus)removed.Result == NewsSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.StoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteNewsFileFailed, fileId, newsId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Reads whether the signed-in user holds Read/Write on the News feature of the portal (fresh from the database, never from the request).
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>True for Read/Write.</returns>
        public async Task<bool> CanManageAsync(NewsPortal portal)
        {
            return await repository.GetAccessRightAsync(portal) == NewsLimits.ReadWriteAccessRight;
        }

        /// <summary>
        /// Tells whether the signed-in user's token belongs to the calling portal: a Diocese portal token carries no parish, a Parish portal token carries one. All the
        /// services share one token issuer, so a token of the other portal could otherwise reach this portal's API and be scoped and checked as the wrong portal.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller.</param>
        /// <returns>True when the token belongs to the portal.</returns>
        public bool PortalMatches(NewsPortal portal)
        {
            return portal == NewsPortal.Parish ? userContext.ParishId > 0 : userContext.ParishId <= 0;
        }

        /// <summary>
        /// Recognises a PNG, JPEG or PDF file by its first bytes and gives the extension and the content type the server stores it with.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <returns>The extension and the content type, or null when the bytes are none of the three.</returns>
        public static async Task<(string Extension, string ContentType)?> ReadFileTypeAsync(IFormFile file)
        {
            ArgumentNullException.ThrowIfNull(file);
            byte[] header = new byte[NewsLimits.SignatureLength];
            int read;
            using (var stream = file.OpenReadStream())
            {
                read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
            }

            if (header.AsSpan(0, read).StartsWith(NewsLimits.PngSignature))
            {
                return (NewsLimits.PngExtension, DPCommonFilePaths.PngContentType);
            }

            if (header.AsSpan(0, read).StartsWith(NewsLimits.JpegSignature))
            {
                return (NewsLimits.JpgExtension, DPCommonFilePaths.JpegContentType);
            }

            return header.AsSpan(0, read).StartsWith(NewsLimits.PdfSignature) ? (NewsLimits.PdfExtension, DPCommonFilePaths.PdfContentType) : null;
        }

        /// <summary>
        /// Removes a news file that no row points at any more (a replaced or removed banner, a removed file, or the new file of a refused or failed save); a failure is
        /// logged and never changes the answer.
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
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.NewsFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.NewsFileCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of dbo.usp_News_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="notFoundCode">The status code of NotFound (Forbidden for an insert: the caller may not manage; NotFound otherwise).</param>
        /// <param name="notFoundMessage">The message of NotFound.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(NewsSaveStatus status, int notFoundCode, string notFoundMessage)
        {
            return status switch
            {
                NewsSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid),
                NewsSaveStatus.NewsTypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsTypeNotAllowed),
                NewsSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid),
                NewsSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid),
                NewsSaveStatus.TooManyFiles => (ErrorCodes.BadRequest, DPCommonMessages.NewsTooManyFiles),
                NewsSaveStatus.AlreadyConverted => (ErrorCodes.Conflict, DPCommonMessages.NewsEventAlreadyConverted),
                NewsSaveStatus.EventNotPublished => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsEventNotPublished),
                NewsSaveStatus.EventNotFinished => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsEventNotFinished),
                NewsSaveStatus.NotFound => (notFoundCode, notFoundMessage),
                NewsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
