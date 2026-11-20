namespace CatholicConnect.Event.API.Controllers.Speaker
{
    /// <summary>
    /// API controller for the speakers of an event: the list, the existing-users picker, view, add, edit, delete and the logo of each speaker of an event of the
    /// signed-in user's parish. Every action needs a signed-in user with the right on the Speakers feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISpeakerService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Speakers)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Speaker.ControllerDescription)]
    public class SpeakerController(ISpeakerService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the speakers of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Speakers page (cards with search, sort and paging).
        /// Request Flow: Client API GET -> SpeakerController.GetSpeakers() -> ISpeakerService.GetSpeakerListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.GetSpeakerListAsync().
        /// Response Details: Standard ResultArgs holding an EventContentPage of SpeakerResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Speakers feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSpeakers)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.GetSpeakersSummary, Description = EventSwaggerOperationDocs.Speaker.GetSpeakersDescription)]
        public async Task<IActionResult> GetSpeakers([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetSpeakerListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> SpeakerController.GetSpeakerById() -> ISpeakerService.GetSpeakerByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.GetSpeakerByIdAsync().
        /// Response Details: Standard ResultArgs holding a SpeakerResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The speaker.</returns>
        /// <response code="200">The speaker.</response>
        /// <response code="403">No right on the Speakers feature.</response>
        /// <response code="404">No such speaker of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSpeakerById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.GetSpeakerByIdSummary, Description = EventSwaggerOperationDocs.Speaker.GetSpeakerByIdDescription)]
        public async Task<IActionResult> GetSpeakerById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSpeakerByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active users of the parish that can be chosen as speakers.
        /// </summary>
        /// <remarks>
        /// Purpose: The existing-users picker of the speaker form (server search).
        /// Request Flow: Client API GET -> SpeakerController.GetExistingUsers() -> ISpeakerService.GetExistingUserListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.GetExistingUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SpeakerUserResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The event, paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Speakers feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetExistingUsers)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.GetExistingUsersSummary, Description = EventSwaggerOperationDocs.Speaker.GetExistingUsersDescription)]
        public async Task<IActionResult> GetExistingUsers([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetExistingUserListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a speaker as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a speaker card and the edit form (the app loads it as a blob).
        /// Request Flow: Client API GET -> SpeakerController.GetSpeakerLogo() -> ISpeakerService.GetSpeakerLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.GetSpeakerLogoAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Speakers feature.</response>
        /// <response code="404">No logo for this speaker in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSpeakerLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.GetSpeakerLogoSummary, Description = EventSwaggerOperationDocs.Speaker.GetSpeakerLogoDescription)]
        public async Task<IActionResult> GetSpeakerLogo([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetSpeakerLogoAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a speaker to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form (a typed speaker or an existing user of the parish).
        /// Request Flow: Client API POST -> SpeakerController.SaveSpeaker() -> ISpeakerService.AddSpeakerAsync() -> Database.
        /// Validation Details: SpeakerDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.AddSpeakerAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The new speaker identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Speakers feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The e-mail or user is already a speaker of the event, the event is Completed, or the Speakers module is off.</response>
        /// <response code="422">The selected user is not an active user of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveSpeaker)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.SaveSpeakerSummary, Description = EventSwaggerOperationDocs.Speaker.SaveSpeakerDescription)]
        public async Task<IActionResult> SaveSpeaker([FromQuery] int eventId, [FromBody] SpeakerDTO input)
        {
            return ApiResultArgs(await service.AddSpeakerAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the logo of a speaker, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the speaker form (sent after the speaker is saved).
        /// Request Flow: Client API POST (multipart, part "file") -> SpeakerController.UploadSpeakerLogo() -> ISpeakerService.UploadSpeakerLogoAsync() -> Database and file folder.
        /// Validation Details: EventLogoDTOValidator runs before the action (type, signature, size); FeatureAccessFilter checks Read/Write on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.UploadSpeakerLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The file is missing, too large or not a PNG, JPEG or GIF image.</response>
        /// <response code="403">No Read/Write right on the Speakers feature.</response>
        /// <response code="404">No such speaker of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Speakers module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadSpeakerLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.UploadSpeakerLogoSummary, Description = EventSwaggerOperationDocs.Speaker.UploadSpeakerLogoDescription)]
        public async Task<IActionResult> UploadSpeakerLogo([FromQuery] int eventId, [FromQuery] int id, [FromForm] EventLogoDTO input)
        {
            return ApiResultArgs(await service.UploadSpeakerLogoAsync(eventId, id, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> SpeakerController.UpdateSpeaker() -> ISpeakerService.UpdateSpeakerAsync() -> Database.
        /// Validation Details: SpeakerDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.UpdateSpeakerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Speakers feature.</response>
        /// <response code="404">No such speaker of the event in the parish.</response>
        /// <response code="409">The e-mail or user is already a speaker of the event, the event is Completed, or the Speakers module is off.</response>
        /// <response code="422">The selected user is not an active user of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateSpeaker)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.UpdateSpeakerSummary, Description = EventSwaggerOperationDocs.Speaker.UpdateSpeakerDescription)]
        public async Task<IActionResult> UpdateSpeaker([FromQuery] int eventId, [FromQuery] int id, [FromBody] SpeakerDTO input)
        {
            return ApiResultArgs(await service.UpdateSpeakerAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a speaker card.
        /// Request Flow: Client API DELETE -> SpeakerController.DeleteSpeaker() -> ISpeakerService.DeleteSpeakerAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.DeleteSpeakerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Speakers feature.</response>
        /// <response code="404">No such speaker of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Speakers module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSpeaker)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.DeleteSpeakerSummary, Description = EventSwaggerOperationDocs.Speaker.DeleteSpeakerDescription)]
        public async Task<IActionResult> DeleteSpeaker([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSpeakerAsync(eventId, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: Client API DELETE -> SpeakerController.DeleteSpeakerLogo() -> ISpeakerService.DeleteSpeakerLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Speakers feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISpeakerService.DeleteSpeakerLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Speakers feature.</response>
        /// <response code="404">No such speaker of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Speakers module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSpeakerLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Speaker.DeleteSpeakerLogoSummary, Description = EventSwaggerOperationDocs.Speaker.DeleteSpeakerLogoDescription)]
        public async Task<IActionResult> DeleteSpeakerLogo([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSpeakerLogoAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
