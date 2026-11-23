namespace CatholicConnect.Event.API.Controllers.PhotoGallery
{
    /// <summary>
    /// API controller for the photo gallery of an event: the list, a photo as a file, the upload and the delete of the photos of an event of the signed-in user's
    /// parish. Files are stored by the server under server-chosen names and read only through GetPhoto; the browser never receives a path. Every action needs a
    /// signed-in user with the right on the Photo Gallery feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IPhotoGalleryService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.PhotoGallery)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.PhotoGallery.ControllerDescription)]
    public class PhotoGalleryController(IPhotoGalleryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the photos of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Photo Gallery page (a grid of photos, newest first).
        /// Request Flow: Client API GET -> PhotoGalleryController.GetPhotos() -> IPhotoGalleryService.GetPhotoListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPhotoGalleryService.GetPhotoListAsync().
        /// Response Details: Standard ResultArgs holding an EventContentPage of EventPhotoResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Photo Gallery feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetPhotos)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PhotoGallery.GetPhotosSummary, Description = EventSwaggerOperationDocs.PhotoGallery.GetPhotosDescription)]
        public async Task<IActionResult> GetPhotos([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetPhotoListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one photo of an event as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo in the grid and the lightbox (the app loads it as a blob).
        /// Request Flow: Client API GET -> PhotoGalleryController.GetPhoto() -> IPhotoGalleryService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPhotoGalleryService.GetPhotoAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Photo Gallery feature.</response>
        /// <response code="404">No such photo of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetPhoto)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PhotoGallery.GetPhotoSummary, Description = EventSwaggerOperationDocs.PhotoGallery.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads one to ten photos to the gallery of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload page of the gallery.
        /// Request Flow: Client API POST (multipart, part "files") -> PhotoGalleryController.UploadPhotos() -> IPhotoGalleryService.UploadPhotosAsync() -> Database and file folder.
        /// Validation Details: EventPhotosDTOValidator runs before the action (type, signature, size, count); FeatureAccessFilter checks Read/Write on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPhotoGalleryService.UploadPhotosAsync().
        /// Response Details: Standard ResultArgs holding the new photo ids with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>The new photo identifiers.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">A file is missing, too large or not a PNG, JPEG or GIF image, or too many files were sent.</response>
        /// <response code="403">No Read/Write right on the Photo Gallery feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or the Photo Gallery module is off.</response>
        /// <response code="422">The event would have more than 200 photos.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadPhotos)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PhotoGallery.UploadPhotosSummary, Description = EventSwaggerOperationDocs.PhotoGallery.UploadPhotosDescription)]
        public async Task<IActionResult> UploadPhotos([FromQuery] int eventId, [FromForm] EventPhotosDTO input)
        {
            return ApiResultArgs(await service.UploadPhotosAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one photo of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a photo.
        /// Request Flow: Client API DELETE -> PhotoGalleryController.DeletePhoto() -> IPhotoGalleryService.DeletePhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPhotoGalleryService.DeletePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Photo Gallery feature.</response>
        /// <response code="404">No such photo of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Photo Gallery module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeletePhoto)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PhotoGallery.DeletePhotoSummary, Description = EventSwaggerOperationDocs.PhotoGallery.DeletePhotoDescription)]
        public async Task<IActionResult> DeletePhoto([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePhotoAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
