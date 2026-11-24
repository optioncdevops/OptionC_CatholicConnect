namespace CatholicConnect.DPCommon.Application.Services.ChurchEvent
{
    /// <summary>
    /// Business-logic implementation of IChurchEventService for the DPCommon library (the Events feature shared by the Diocese and Parish portals).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Events pages of both portals: refuses a token of the other portal, reads the caller's Read/Write right on the portal's Events
    ///   feature (never from the request) and passes it to the procedure as @CanManage, sanitizes the rich text and clears the values a choice switches off, stores and removes
    ///   the banner, gallery and flyer files under the shared file root (folder Events/, server-chosen names, the type taken from the bytes; a new flyer replaces the old one),
    ///   serves a file only after the procedure said the event is visible, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures.
    /// </summary>
    public class ChurchEventService(IChurchEventRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ChurchEventService> logger): IChurchEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the List view of the Events page (server-side paging, search, sort and filters).
        /// Request Flow: ChurchEventController.GetEventList() -> ChurchEventService.GetListAsync() -> IChurchEventRepository.GetAccessRightAsync() and GetListAsync().
        /// Validation Details: ChurchEventQueryDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Reads the right on the feature (Read/Write sees every status of the own scope); passes the paging, search, sort and filters on as given.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden (a token of the other portal); InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of ChurchEventListResult.</returns>
        public async Task<ResultArgs> GetListAsync(ChurchEventPortal portal, ChurchEventQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventListFailed, userContext.DioceseId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one event the caller may see with its parishes, roles, files and related events.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page (also opened from the Diocese Calendar).
        /// Request Flow: ChurchEventController.GetEventById() -> ChurchEventService.GetByIdAsync() -> IChurchEventRepository.GetAccessRightAsync() and GetByIdAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: An event of another scope, a deleted one, or one the caller may not see (status, dates, parishes, roles) answers NotFound; a caller without
        /// Read/Write on Events (a Diocese Calendar user among them) sees live events only.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the event; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs containing a ChurchEventDetailResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(ChurchEventPortal portal, int id)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Category filter of the list and the Month view.
        /// Request Flow: ChurchEventController.GetEventOptions() -> ChurchEventService.GetOptionsAsync() -> IChurchEventRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IChurchEventRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>ResultArgs containing a ChurchEventOptionsResult.</returns>
        public async Task<ResultArgs> GetOptionsAsync(ChurchEventPortal portal)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the occurrences of the visible published events inside a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Month view of the Events page and the Diocese Calendar page.
        /// Request Flow: ChurchEventController.GetEventCalendar() -> ChurchEventService.GetCalendarAsync() -> IChurchEventRepository.GetAccessRightAsync() and GetCalendarAsync().
        /// Validation Details: ChurchEventCalendarQueryDTOValidator ran before the action (two valid days at most 62 days apart); the request must carry a user whose token
        /// belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Reads the right on the feature (a manager also sees published events outside their publish window); the procedure expands the repetitions of a
        /// recurring event set-based, one row per occurrence.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.GetCalendarAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the occurrences; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="query">The range and the category.</param>
        /// <returns>ResultArgs containing a list of ChurchEventOccurrenceResult.</returns>
        public async Task<ResultArgs> GetCalendarAsync(ChurchEventPortal portal, ChurchEventCalendarQueryDTO query)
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
                    result.ResultData = await repository.GetCalendarAsync(canManage, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventCalendarFailed, query.FromDate, query.ToDate, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the banner of an event the caller may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banner; the browser never receives a file path.
        /// Request Flow: ChurchEventController.GetBanner() -> ChurchEventService.GetBannerAsync() -> IChurchEventRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The procedure answers the stored banner only for a visible event; the file is read under the shared root's Events folder; no banner, an event the
        /// caller may not see, or a missing file answers NotFound.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.GetStoredFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg, shown inline); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetBannerAsync(ChurchEventPortal portal, int eventId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, eventId, null);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.EventsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.ChurchEventFileMissing, stored.StoredName, eventId);
                    }

                    result.StatusCode = stored is null || content is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = stored is null || content is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = stored is null || content is null ? null : new FileDownloadResult { Content = content, ContentType = stored.ContentType };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventFileFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a gallery image or the flyer of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a gallery image or an image flyer, or download a PDF flyer; the browser never receives a file path.
        /// Request Flow: ChurchEventController.GetFile() -> ChurchEventService.GetFileAsync() -> IChurchEventRepository.GetStoredFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for the banner; a PDF is answered with its original name (download), an image inline.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.GetStoredFileAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetFileAsync(ChurchEventPortal portal, int eventId, int fileId)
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
                    var stored = await repository.GetStoredFileAsync(canManage, eventId, fileId);
                    byte[]? content = stored is null ? null : await fileHandler.GetFileAsync(DPCommonFilePaths.EventsFolder, stored.StoredName);
                    if (stored is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.ChurchEventFileMissing, stored.StoredName, eventId);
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetChurchEventFileFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event in the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: ChurchEventController.SaveEvent() -> ChurchEventService.AddAsync() -> IChurchEventRepository.GetAccessRightAsync() and AddAsync().
        /// Validation Details: ChurchEventDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: ApplyFormRules sanitizes the description (ConversionHelper.ToSafeRichText), clears the Parish portal's audience parishes and the values a choice
        /// switches off; maps the procedure outcome (Created with the new id; Forbidden without Read/Write; UnprocessableEntity for the category, a role or the parishes).
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(ChurchEventPortal portal, ChurchEventDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((ChurchEventSaveStatus)saved.Result, ErrorCodes.Forbidden, ErrorMessages.Forbidden);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveChurchEventFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the banner of an editable event, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Banner button of the edit form.
        /// Request Flow: ChurchEventController.UploadBanner() -> ChurchEventService.UploadBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and IChurchEventRepository.SetBannerAsync().
        /// Validation Details: ChurchEventBannerUploadDTOValidator ran before the action (a PNG or JPEG by its bytes, at most 5 MB); the request must carry a user whose token
        /// belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the file's signature (never from the client); nothing is written unless the event is editable by
        /// the caller (IsEditable of IChurchEventRepository.GetByIdAsync); the file is stored under a server-chosen name in the Events folder before the save; the previous
        /// banner is removed after the save, the new file when the save is refused or fails.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync(), IChurchEventRepository.GetByIdAsync() and IChurchEventRepository.SetBannerAsync().
        /// Response Details: Success with "Banner Uploaded Successfully."; BadRequest (not a PNG or JPEG); UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadBannerAsync(ChurchEventPortal portal, ChurchEventBannerUploadDTO input)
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
                    result.StatusMessage = DPCommonMessages.NewsImageInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.EventId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.EventsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.SetBannerAsync(canManage, new ChurchEventFileStoreDTO { EventId = input.EventId, OriginalName = Path.GetFileName(input.File.FileName), StoredName = storedName });
                        bool done = (ChurchEventSaveStatus)saved.Result == ChurchEventSaveStatus.Done;
                        result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                        result.StatusMessage = done ? DPCommonMessages.NewsBannerUploaded : ErrorMessages.NoRecordFound;
                        staleFile = done ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetChurchEventBannerFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Stores a gallery image or the flyer of an editable event (a new flyer replaces the previous one).
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload buttons of the gallery and the flyer on the edit form.
        /// Request Flow: ChurchEventController.UploadFile() -> ChurchEventService.UploadFileAsync() -> IFileHandlerService.SaveFileAsAsync() and IChurchEventRepository.AddFileAsync().
        /// Validation Details: ChurchEventFileUploadDTOValidator ran before the action (kind 1: PNG or JPEG of at most 5 MB; kind 2: PNG, JPEG or PDF of at most 10 MB; by the
        /// bytes); the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: The extension and the content type come from the signature and must suit the kind; nothing is written unless the event is editable by the caller
        /// (IsEditable of IChurchEventRepository.GetByIdAsync); the file is stored under a server-chosen name before the save and removed again when the save is refused or
        /// fails; the flyer it replaced is removed after the save.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync(), IChurchEventRepository.GetByIdAsync() and IChurchEventRepository.AddFileAsync().
        /// Response Details: Created with "File Uploaded Successfully." and the file id; BadRequest (type, or the gallery is full); UnAuthorized; Forbidden; NotFound;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The event, the kind and the file.</param>
        /// <returns>ResultArgs with the outcome and the new file identifier.</returns>
        public async Task<ResultArgs> UploadFileAsync(ChurchEventPortal portal, ChurchEventFileUploadDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                var type = input.File is null ? null : await NewsService.ReadFileTypeAsync(input.File);
                bool flyer = input.Kind == (int)ChurchEventFileKind.Flyer;
                bool typeMatches = type is not null && (flyer || type.Value.ContentType != DPCommonFilePaths.PdfContentType);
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
                    result.StatusMessage = flyer ? DPCommonMessages.ChurchEventFlyerInvalidType : DPCommonMessages.NewsImageInvalidType;
                }
                else
                {
                    bool canManage = await CanManageAsync(portal);
                    var current = await repository.GetByIdAsync(canManage, input.EventId);
                    if (current is not { Item.IsEditable: true })
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, DPCommonFilePaths.EventsFolder, $"{Guid.NewGuid():N}{type.Value.Extension}");
                        var saved = await repository.AddFileAsync(canManage, new ChurchEventFileStoreDTO
                        {
                            EventId = input.EventId,
                            Kind = input.Kind,
                            OriginalName = Path.GetFileName(input.File.FileName),
                            StoredName = storedName,
                            ContentType = type.Value.ContentType,
                            SizeBytes = checked((int)input.File.Length)
                        });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, DPCommonMessages.NewsFileUploaded) : MapRefusal((ChurchEventSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? saved.PreviousStoredName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UploadChurchEventFileFailed, input.EventId, userContext.UserId);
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
        /// Updates an event of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: ChurchEventController.UpdateEvent() -> ChurchEventService.UpdateAsync() -> IChurchEventRepository.GetAccessRightAsync() and UpdateAsync().
        /// Validation Details: ChurchEventUpdateDTOValidator ran before the action; the request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: As for an add (ApplyFormRules); an event of another scope, a diocese event edited from the Parish portal, a deleted event or a caller without
        /// Read/Write answers NotFound.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(ChurchEventPortal portal, ChurchEventUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (ChurchEventSaveStatus)saved.Result == ChurchEventSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((ChurchEventSaveStatus)saved.Result, ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateChurchEventFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ChurchEventController.DeleteEvent() -> ChurchEventService.DeleteAsync() -> IChurchEventRepository.GetAccessRightAsync() and DeleteAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: A soft delete; the files of the event stay in the folder (files are deleted only after a remove or a replace). An event of another scope answers NotFound.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(ChurchEventPortal portal, int id)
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
                    bool done = (ChurchEventSaveStatus)deleted.Result == ChurchEventSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteChurchEventFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the banner of an editable event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner button of the edit form.
        /// Request Flow: ChurchEventController.RemoveBanner() -> ChurchEventService.RemoveBannerAsync() -> IChurchEventRepository.SetBannerAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Clears the banner of the row and removes its file; an event without a banner or not editable answers NotFound.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.SetBannerAsync() with no names.
        /// Response Details: Success with "Banner Removed Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveBannerAsync(ChurchEventPortal portal, int eventId)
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
                    var removed = await repository.SetBannerAsync(canManage, new ChurchEventFileStoreDTO { EventId = eventId });
                    bool done = (ChurchEventSaveStatus)removed.Result == ChurchEventSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? DPCommonMessages.NewsBannerRemoved : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.PreviousStoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SetChurchEventBannerFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        /// <summary>
        /// Removes a gallery image or the flyer of an editable event.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: ChurchEventController.DeleteFile() -> ChurchEventService.DeleteFileAsync() -> IChurchEventRepository.RemoveFileAsync().
        /// Validation Details: The request must carry a user whose token belongs to the calling portal (Forbidden otherwise).
        /// Business Logic: Deletes the row (hard delete) and then its file; a file of another event or an event that is not editable answers NotFound.
        /// Repository Interaction: Calls IChurchEventRepository.GetAccessRightAsync() and IChurchEventRepository.RemoveFileAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteFileAsync(ChurchEventPortal portal, int eventId, int fileId)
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
                    var removed = await repository.RemoveFileAsync(canManage, eventId, fileId);
                    bool done = (ChurchEventSaveStatus)removed.Result == ChurchEventSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                    staleFile = done ? removed.StoredName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteChurchEventFileFailed, fileId, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            RemoveStaleFile(staleFile);
            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Reads whether the signed-in user holds Read/Write on the Events feature of the portal (fresh from the database, never from the request). A Diocese Calendar user
        /// (feature 40 only) holds no right on Events, so is never a manager.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller; the token must belong to it.</param>
        /// <returns>True for Read/Write.</returns>
        public async Task<bool> CanManageAsync(ChurchEventPortal portal)
        {
            return await repository.GetAccessRightAsync(portal) == NewsLimits.ReadWriteAccessRight;
        }

        /// <summary>
        /// Tells whether the signed-in user's token belongs to the calling portal: a Diocese portal token carries no parish, a Parish portal token carries one. All the
        /// services share one token issuer, so a token of the other portal could otherwise reach this portal's API and be scoped and checked as the wrong portal.
        /// </summary>
        /// <param name="portal">The calling portal, fixed by its controller.</param>
        /// <returns>True when the token belongs to the portal.</returns>
        public bool PortalMatches(ChurchEventPortal portal)
        {
            return portal == ChurchEventPortal.Parish ? userContext.ParishId > 0 : userContext.ParishId <= 0;
        }

        /// <summary>
        /// Prepares a validated form for the save: the description is sanitized (ConversionHelper.ToSafeRichText); the Parish portal's AllParishes and parishes are cleared;
        /// the times of an all-day event, the repeat end of a one-off event and the registration link and deadline of an event without registration are cleared (the form
        /// may still carry them; the procedure stores them NULL as well).
        /// </summary>
        /// <param name="portal">The calling portal.</param>
        /// <param name="input">The form, changed in place.</param>
        public static void ApplyFormRules(ChurchEventPortal portal, ChurchEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            input.Description = ConversionHelper.ToSafeRichText(input.Description) ?? string.Empty;
            if (portal == ChurchEventPortal.Parish)
            {
                input.AllParishes = false;
                input.ParishIds = [];
            }

            if (input.IsAllDay)
            {
                input.TimeFrom = null;
                input.TimeTo = null;
            }

            if (input.Recurrence == ChurchEventLimits.RecurrenceNone)
            {
                input.RecurrenceUntil = null;
            }

            if (!input.IsRegistrationRequired)
            {
                input.RegistrationUrl = null;
                input.RegistrationDeadline = null;
            }
        }

        /// <summary>
        /// Removes an event file that no row points at any more (a replaced or removed banner, a replaced flyer, a removed file, or the new file of a refused or failed save);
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
                fileHandler.DeleteFile(Path.Combine(DPCommonFilePaths.EventsFolder, staleFile));
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, DPCommonLogMessages.ChurchEventFileCleanupFailed, staleFile);
            }
        }

        /// <summary>
        /// Maps a refused outcome of dbo.usp_ChurchEvent_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="notFoundCode">The status code of NotFound (Forbidden for an insert: the caller may not manage; NotFound otherwise).</param>
        /// <param name="notFoundMessage">The message of NotFound.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(ChurchEventSaveStatus status, int notFoundCode, string notFoundMessage)
        {
            return status switch
            {
                ChurchEventSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid),
                ChurchEventSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsRoleInvalid),
                ChurchEventSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsParishInvalid),
                ChurchEventSaveStatus.TooManyFiles => (ErrorCodes.BadRequest, DPCommonMessages.ChurchEventTooManyImages),
                ChurchEventSaveStatus.NotFound => (notFoundCode, notFoundMessage),
                ChurchEventSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
