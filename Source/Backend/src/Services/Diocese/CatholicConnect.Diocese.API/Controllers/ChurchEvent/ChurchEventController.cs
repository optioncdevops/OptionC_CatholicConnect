namespace CatholicConnect.Diocese.API.Controllers.ChurchEvent
{
    /// <summary>
    /// API controller for the Events screens of the Diocese microservice (menu feature "Events"): the diocese events of the signed-in user's diocese, targeted to all or chosen
    /// parishes and to roles, with a banner, a gallery and a flyer, and their calendar. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change (and sees the drafts and the expired events). The Diocese Calendar page (feature 40) reads the events too: a read right on it also allows
    /// GetEventCalendar, GetEventOptions, GetEventById, GetBanner and GetFile (such a caller is never a manager, so sees live events only); no change action accepts it. The
    /// portal (Diocese) is fixed by this controller and passed to the shared DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - IChurchEventService (DPCommon, shared with the Parish portal) applies the business rules, stores the files and returns ResultArgs; the diocese is the signed-in user's
    ///   and, as a Diocese portal user has no parish, every event written here is a diocese event.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Events)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.ChurchEvent.ControllerDescription)]
    public class ChurchEventController(IChurchEventService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese events the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The List view of the Events page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> ChurchEventController.GetEventList() -> IChurchEventService.GetListAsync() -> Database.
        /// Validation Details: ChurchEventQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ChurchEventListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetEventList)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetEventListSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetEventListDescription)]
        public async Task<IActionResult> GetEventList([FromQuery] ChurchEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(ChurchEventPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one diocese event the signed-in user may see with its parishes, roles, files and related events.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page (also opened from the Diocese Calendar).
        /// Request Flow: Client API GET -> ChurchEventController.GetEventById() -> IChurchEventService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the read right on the Events feature or, failing that, on the Diocese Calendar feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a ChurchEventDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The event.</returns>
        /// <response code="200">The event.</response>
        /// <response code="403">No read right on Events or Diocese Calendar.</response>
        /// <response code="404">No such event the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.Events, DioceseFeature.DioceseCalendar)]
        [ActionName(ApiActionName.Diocese.GetEventById)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetEventByIdSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetEventByIdDescription)]
        public async Task<IActionResult> GetEventById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(ChurchEventPortal.Diocese, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories, the roles and the parishes the event form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Category filter of the list and of the Month view (the Diocese Calendar page among them).
        /// Request Flow: Client API GET -> ChurchEventController.GetEventOptions() -> IChurchEventService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the read right on the Events feature or, failing that, on the Diocese Calendar feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ChurchEventOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No read right on Events or Diocese Calendar.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.Events, DioceseFeature.DioceseCalendar)]
        [ActionName(ApiActionName.Diocese.GetEventOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetEventOptionsSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetEventOptionsDescription)]
        public async Task<IActionResult> GetEventOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(ChurchEventPortal.Diocese), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the occurrences of the published diocese events the signed-in user may see inside a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Month view of the Events page and the Diocese Calendar page.
        /// Request Flow: Client API GET -> ChurchEventController.GetEventCalendar() -> IChurchEventService.GetCalendarAsync() -> Database.
        /// Validation Details: ChurchEventCalendarQueryDTOValidator runs before the action; FeatureAccessFilter checks the read right on the Events feature or, failing that,
        /// on the Diocese Calendar feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding a list of ChurchEventOccurrenceResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The range (fromDate, toDate as yyyy-MM-dd, at most 62 days apart) and the category.</param>
        /// <returns>The occurrences.</returns>
        /// <response code="200">The occurrences.</response>
        /// <response code="400">The range is invalid.</response>
        /// <response code="403">No read right on Events or Diocese Calendar.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.Events, DioceseFeature.DioceseCalendar)]
        [ActionName(ApiActionName.Diocese.GetEventCalendar)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetEventCalendarSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetEventCalendarDescription)]
        public async Task<IActionResult> GetEventCalendar([FromQuery] ChurchEventCalendarQueryDTO query)
        {
            return ApiResultArgs(await service.GetCalendarAsync(ChurchEventPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the banner of a diocese event the signed-in user may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banner; the browser never receives a file path.
        /// Request Flow: Client API GET -> ChurchEventController.GetBanner() -> IChurchEventService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the read right on the Events feature or, failing that, on the Diocese Calendar feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No read right on Events or Diocese Calendar.</response>
        /// <response code="404">No banner, or no such event the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.Events, DioceseFeature.DioceseCalendar)]
        [ActionName(ApiActionName.Diocese.GetBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetBannerSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetBannerDescription)]
        public async Task<IActionResult> GetBanner([FromQuery] int eventId)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(ChurchEventPortal.Diocese, eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a gallery image or the flyer of a diocese event the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a gallery image or an image flyer, or download a PDF flyer; the browser never receives a file path.
        /// Request Flow: Client API GET -> ChurchEventController.GetFile() -> IChurchEventService.GetFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the read right on the Events feature or, failing that, on the Diocese Calendar feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.GetFileAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No read right on Events or Diocese Calendar.</response>
        /// <response code="404">No such file of an event the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.Events, DioceseFeature.DioceseCalendar)]
        [ActionName(ApiActionName.Diocese.GetFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.GetFileSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.GetFileDescription)]
        public async Task<IActionResult> GetFile([FromQuery] int eventId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetFileAsync(ChurchEventPortal.Diocese, eventId, fileId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> ChurchEventController.SaveEvent() -> IChurchEventService.AddAsync() -> Database.
        /// Validation Details: ChurchEventDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="422">The category, a role or a parish is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveEvent)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.SaveEventSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.SaveEventDescription)]
        public async Task<IActionResult> SaveEvent([FromBody] ChurchEventDTO input)
        {
            return ApiResultArgs(await service.AddAsync(ChurchEventPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the banner of a diocese event, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Banner button of the edit form.
        /// Request Flow: Client API POST -> ChurchEventController.UploadBanner() -> IChurchEventService.UploadBannerAsync() -> Database and file folder.
        /// Validation Details: ChurchEventBannerUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.UploadBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such event in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.UploadBannerSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.UploadBannerDescription)]
        public async Task<IActionResult> UploadBanner([FromForm] ChurchEventBannerUploadDTO input)
        {
            return ApiResultArgs(await service.UploadBannerAsync(ChurchEventPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores a gallery image or the flyer of a diocese event (a new flyer replaces the previous one).
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload buttons of the gallery and the flyer on the edit form.
        /// Request Flow: Client API POST -> ChurchEventController.UploadFile() -> IChurchEventService.UploadFileAsync() -> Database and file folder.
        /// Validation Details: ChurchEventFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.UploadFileAsync().
        /// Response Details: Standard ResultArgs holding the new file identifier with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event, the kind and the file.</param>
        /// <returns>The new file identifier.</returns>
        /// <response code="201">Uploaded.</response>
        /// <response code="400">No file, a wrong type or size, or the gallery is full.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such event in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.UploadFileSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.UploadFileDescription)]
        public async Task<IActionResult> UploadFile([FromForm] ChurchEventFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadFileAsync(ChurchEventPortal.Diocese, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> ChurchEventController.UpdateEvent() -> IChurchEventService.UpdateAsync() -> Database.
        /// Validation Details: ChurchEventUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such event in the scope.</response>
        /// <response code="422">The category, a role or a parish is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateEvent)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.UpdateEventSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.UpdateEventDescription)]
        public async Task<IActionResult> UpdateEvent([FromBody] ChurchEventUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(ChurchEventPortal.Diocese, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> ChurchEventController.DeleteEvent() -> IChurchEventService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such event in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteEvent)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.DeleteEventSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.DeleteEventDescription)]
        public async Task<IActionResult> DeleteEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(ChurchEventPortal.Diocese, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the banner of a diocese event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner button of the edit form.
        /// Request Flow: Client API DELETE -> ChurchEventController.RemoveBanner() -> IChurchEventService.RemoveBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.RemoveBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No banner, or no such event in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.RemoveBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.RemoveBannerSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.RemoveBannerDescription)]
        public async Task<IActionResult> RemoveBanner([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.RemoveBannerAsync(ChurchEventPortal.Diocese, eventId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a gallery image or the flyer of a diocese event.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: Client API DELETE -> ChurchEventController.DeleteFile() -> IChurchEventService.DeleteFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls IChurchEventService.DeleteFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such file of an event in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ChurchEvent.DeleteFileSummary, Description = DioceseSwaggerOperationDocs.ChurchEvent.DeleteFileDescription)]
        public async Task<IActionResult> DeleteFile([FromQuery] int eventId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.DeleteFileAsync(ChurchEventPortal.Diocese, eventId, fileId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
