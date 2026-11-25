namespace CatholicConnect.Donor.API.Controllers.Event
{
    /// <summary>
    /// API controller for Donor's own events of the Admin's organisation (legacy D-B.5 rebuilt; the event record and in-kind items of the EMS
    /// editor, copied once into Donor.Event / Donor.EventItem with the same ids): list, add, edit and delete with items, images, and the event
    /// picker of the donation screens. Admin only; the organisation is always the one of the token and the role is re-checked on the server by
    /// DonorRoleAccessFilter. An event of another organisation answers 404.
    /// Service Responsibility:
    /// - IEventService runs the event procedure, stores and serves the images, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Event.ControllerDescription)]
    public class EventController(IEventService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event List.
        /// Request Flow: Client API GET -> EventController.GetList() -> IEventService.GetListAsync() -> Database.
        /// Validation Details: EventQueryDTOValidator runs before the action (paging, search, sort, status 1 to 4, date range).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EventListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix), sortBy (start, name, status), sortDescending, statusId, dateFrom, dateTo.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.GetListSummary, Description = DonorSwaggerOperationDocs.Event.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] EventQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one event with its items and images.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Form in edit mode.
        /// Request Flow: Client API GET -> EventController.GetById() -> IEventService.GetByIdAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an EventDetailResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The event.</returns>
        /// <response code="200">The event.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is unknown, deleted or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.GetByIdSummary, Description = DonorSwaggerOperationDocs.Event.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetByIdAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an image of an event as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show an event image; the browser never receives a path.
        /// Request Flow: Client API GET -> EventController.GetImage() -> IEventService.GetImageAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetImageAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The image is unknown, its event deleted or of another organisation, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.GetImageSummary, Description = DonorSwaggerOperationDocs.Event.GetImageDescription)]
        public async Task<IActionResult> GetImage([FromQuery] int eventId, [FromQuery] int imageId)
        {
            return ApiFileResultArgs(await service.GetImageAsync(eventId, imageId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the organisation's fund-raising events for a picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event selects of the donation screens.
        /// Request Flow: Client API GET -> EventController.GetPicker() -> IEventService.GetPickerAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetPickerAsync().
        /// Response Details: Standard ResultArgs holding a list of EventPickerResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <param name="includeDeleted">True to list deleted events too (the donation-list filter).</param>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPicker)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.GetPickerSummary, Description = DonorSwaggerOperationDocs.Event.GetPickerDescription)]
        public async Task<IActionResult> GetPicker([FromQuery] bool includeDeleted = false)
        {
            return ApiResultArgs(await service.GetPickerAsync(includeDeleted), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the default date range of the event list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the Event List filter (legacy: the earliest and latest event date, every row shows).
        /// Request Flow: Client API GET -> EventController.GetDateRange() -> IEventService.GetDateRangeAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetDateRangeAsync().
        /// Response Details: Standard ResultArgs holding a ListDateRangeResult (dateFrom, dateTo; null when no event) with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The range.</returns>
        /// <response code="200">The range.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetDateRange)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.GetDateRangeSummary, Description = DonorSwaggerOperationDocs.Event.GetDateRangeDescription)]
        public async Task<IActionResult> GetDateRange()
        {
            return ApiResultArgs(await service.GetDateRangeAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an event with its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Event.
        /// Request Flow: Client API POST -> EventController.Create() -> IEventService.CreateAsync() -> Database.
        /// Validation Details: EventCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, eventId } with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The event form and its items.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The event was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="409">Another event of the organisation has the name.</response>
        /// <response code="422">The items are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.CreateSummary, Description = DonorSwaggerOperationDocs.Event.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] EventCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores an image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of the Event Form.
        /// Request Flow: Client API POST (multipart) -> EventController.UploadImage() -> IEventService.UploadImageAsync() -> File folder and Database.
        /// Validation Details: EventImageDTOValidator runs before the action (PNG or JPEG by extension and content, at most 1 MB).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.UploadImageAsync().
        /// Response Details: Standard ResultArgs holding { outcome, eventId, eventImageId } with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form fields eventId and file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The image was stored.</response>
        /// <response code="400">No file, too large, or not a PNG or JPEG.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is unknown, deleted or of another organisation.</response>
        /// <response code="422">The event already has 5 images.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.UploadImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.UploadImageSummary, Description = DonorSwaggerOperationDocs.Event.UploadImageDescription)]
        public async Task<IActionResult> UploadImage([FromForm] EventImageDTO input)
        {
            return ApiResultArgs(await service.UploadImageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event and its whole item list.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Event.
        /// Request Flow: Client API PUT -> EventController.Update() -> IEventService.UpdateAsync() -> Database.
        /// Validation Details: EventUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The event, its form and the whole item list.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is unknown, deleted or of another organisation.</response>
        /// <response code="409">Another event of the organisation has the name.</response>
        /// <response code="422">An item is not an item of this event, or two items share a name.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.UpdateSummary, Description = DonorSwaggerOperationDocs.Event.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] EventUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the Event List.
        /// Request Flow: Client API DELETE -> EventController.Delete() -> IEventService.DeleteAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is unknown, already deleted or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.DeleteSummary, Description = DonorSwaggerOperationDocs.Event.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.DeleteAsync(eventId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes an image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The image delete of the Event Form.
        /// Request Flow: Client API DELETE -> EventController.DeleteImage() -> IEventService.DeleteImageAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.DeleteImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The image is unknown, its event deleted or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.DeleteImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Event.DeleteImageSummary, Description = DonorSwaggerOperationDocs.Event.DeleteImageDescription)]
        public async Task<IActionResult> DeleteImage([FromQuery] int eventId, [FromQuery] int imageId)
        {
            return ApiResultArgs(await service.DeleteImageAsync(eventId, imageId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
