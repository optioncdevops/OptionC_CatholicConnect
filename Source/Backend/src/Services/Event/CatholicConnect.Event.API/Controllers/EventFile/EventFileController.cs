namespace CatholicConnect.Event.API.Controllers.EventFile
{
    /// <summary>
    /// API controller for the cover images and the organizer logo of an event. Files are stored by the server under server-chosen names and read only through the
    /// authenticated Get actions; the browser never receives a path. Every action needs a signed-in user with the right on the Events feature.
    /// Service Responsibility:
    /// - IEventFileService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Events)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.EventFile.ControllerDescription)]
    public class EventFileController(IEventFileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one cover image of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a cover image on the edit and view pages (the app loads it as a blob).
        /// Request Flow: Client API GET -> EventFileController.GetEventImage() -> IEventFileService.GetEventImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventFileService.GetEventImageAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="404">No such image in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventFile.GetEventImageSummary, Description = EventSwaggerOperationDocs.EventFile.GetEventImageDescription)]
        public async Task<IActionResult> GetEventImage([FromQuery] int eventId, [FromQuery] int imageId)
        {
            return ApiFileResultArgs(await service.GetEventImageAsync(eventId, imageId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the organizer logo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the organizer logo on the edit and view pages (the app loads it as a blob).
        /// Request Flow: Client API GET -> EventFileController.GetOrganizerLogo() -> IEventFileService.GetOrganizerLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventFileService.GetOrganizerLogoAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="404">No logo for this event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetOrganizerLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventFile.GetOrganizerLogoSummary, Description = EventSwaggerOperationDocs.EventFile.GetOrganizerLogoDescription)]
        public async Task<IActionResult> GetOrganizerLogo([FromQuery] int eventId)
        {
            return ApiFileResultArgs(await service.GetOrganizerLogoAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one to ten cover images of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cover Images card of the edit page.
        /// Request Flow: Client API POST (multipart, part "files") -> EventFileController.UploadEventImages() -> IEventFileService.UploadEventImagesAsync() -> Database and file folder.
        /// Validation Details: EventImagesDTOValidator runs before the action (type, signature, size, count); FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventFileService.UploadEventImagesAsync().
        /// Response Details: Standard ResultArgs holding the new image ids with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>The new image identifiers.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">A file is missing, too large or not a PNG, JPEG or GIF image.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">The event would have more than ten images.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadEventImages)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventFile.UploadEventImagesSummary, Description = EventSwaggerOperationDocs.EventFile.UploadEventImagesDescription)]
        public async Task<IActionResult> UploadEventImages([FromQuery] int eventId, [FromForm] EventImagesDTO input)
        {
            return ApiResultArgs(await service.UploadEventImagesAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the organizer logo of an event, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organizer Logo card of the edit page.
        /// Request Flow: Client API POST (multipart, part "file") -> EventFileController.UploadOrganizerLogo() -> IEventFileService.UploadOrganizerLogoAsync() -> Database and file folder.
        /// Validation Details: EventLogoDTOValidator runs before the action (type, signature, size); FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventFileService.UploadOrganizerLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The file is missing, too large or not a PNG, JPEG or GIF image.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadOrganizerLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventFile.UploadOrganizerLogoSummary, Description = EventSwaggerOperationDocs.EventFile.UploadOrganizerLogoDescription)]
        public async Task<IActionResult> UploadOrganizerLogo([FromQuery] int eventId, [FromForm] EventLogoDTO input)
        {
            return ApiResultArgs(await service.UploadOrganizerLogoAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one cover image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an image.
        /// Request Flow: Client API DELETE -> EventFileController.DeleteEventImage() -> IEventFileService.DeleteEventImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventFileService.DeleteEventImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such image in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteEventImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventFile.DeleteEventImageSummary, Description = EventSwaggerOperationDocs.EventFile.DeleteEventImageDescription)]
        public async Task<IActionResult> DeleteEventImage([FromQuery] int eventId, [FromQuery] int imageId)
        {
            return ApiResultArgs(await service.DeleteEventImageAsync(eventId, imageId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
