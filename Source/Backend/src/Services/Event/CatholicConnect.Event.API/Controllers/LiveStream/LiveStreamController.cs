namespace CatholicConnect.Event.API.Controllers.LiveStream
{
    /// <summary>
    /// API controller for the live streams of an online event of the signed-in user's parish (link-only, decision EV7: no meeting is created with a provider, no key,
    /// no signature). Every action needs a signed-in user with the right on the Photo Gallery feature (live streaming has no right of its own): Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ILiveStreamService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.PhotoGallery)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.LiveStreaming.ControllerDescription)]
    public class LiveStreamController(ILiveStreamService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the live streams of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Live Streaming page.
        /// Request Flow: Client API GET -> LiveStreamController.GetLiveStreams() -> ILiveStreamService.GetLiveStreamListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.GetLiveStreamListAsync().
        /// Response Details: Standard ResultArgs holding a LiveStreamListResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The live streams and the header.</returns>
        /// <response code="200">The list.</response>
        /// <response code="403">No right on the Photo Gallery feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetLiveStreams)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.LiveStreaming.GetLiveStreamsSummary, Description = EventSwaggerOperationDocs.LiveStreaming.GetLiveStreamsDescription)]
        public async Task<IActionResult> GetLiveStreams([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetLiveStreamListAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one live stream of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> LiveStreamController.GetLiveStreamById() -> ILiveStreamService.GetLiveStreamByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.GetLiveStreamByIdAsync().
        /// Response Details: Standard ResultArgs holding a LiveStreamResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The live stream.</returns>
        /// <response code="200">The live stream.</response>
        /// <response code="403">No right on the Photo Gallery feature.</response>
        /// <response code="404">No such live stream of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetLiveStreamById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.LiveStreaming.GetLiveStreamByIdSummary, Description = EventSwaggerOperationDocs.LiveStreaming.GetLiveStreamByIdDescription)]
        public async Task<IActionResult> GetLiveStreamById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetLiveStreamByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live stream to an online event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> LiveStreamController.SaveLiveStream() -> ILiveStreamService.AddLiveStreamAsync() -> Database.
        /// Validation Details: LiveStreamDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.AddLiveStreamAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The new live stream identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Photo Gallery feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed, not online or already has 50 live streams.</response>
        /// <response code="422">The live stream is not within the event's start and end.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveLiveStream)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.LiveStreaming.SaveLiveStreamSummary, Description = EventSwaggerOperationDocs.LiveStreaming.SaveLiveStreamDescription)]
        public async Task<IActionResult> SaveLiveStream([FromQuery] int eventId, [FromBody] LiveStreamDTO input)
        {
            return ApiResultArgs(await service.AddLiveStreamAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> LiveStreamController.UpdateLiveStream() -> ILiveStreamService.UpdateLiveStreamAsync() -> Database.
        /// Validation Details: LiveStreamDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.UpdateLiveStreamAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Photo Gallery feature.</response>
        /// <response code="404">No such live stream of the event in the parish.</response>
        /// <response code="409">The event is Completed or not online.</response>
        /// <response code="422">The live stream is not within the event's start and end.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateLiveStream)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.LiveStreaming.UpdateLiveStreamSummary, Description = EventSwaggerOperationDocs.LiveStreaming.UpdateLiveStreamDescription)]
        public async Task<IActionResult> UpdateLiveStream([FromQuery] int eventId, [FromQuery] int id, [FromBody] LiveStreamDTO input)
        {
            return ApiResultArgs(await service.UpdateLiveStreamAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a live stream.
        /// Request Flow: Client API DELETE -> LiveStreamController.DeleteLiveStream() -> ILiveStreamService.DeleteLiveStreamAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Photo Gallery feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.DeleteLiveStreamAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Photo Gallery feature.</response>
        /// <response code="404">No such live stream of the event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteLiveStream)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.LiveStreaming.DeleteLiveStreamSummary, Description = EventSwaggerOperationDocs.LiveStreaming.DeleteLiveStreamDescription)]
        public async Task<IActionResult> DeleteLiveStream([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteLiveStreamAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
