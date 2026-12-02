namespace CatholicConnect.Event.API.Controllers.Sponsor
{
    /// <summary>
    /// API controller for the sponsors of an event: the list, view, add, edit, delete and the logo of each sponsor of an event of the
    /// signed-in user's parish. Every action needs a signed-in user with the right on the Sponsors feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISponsorService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Sponsors)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Sponsor.ControllerDescription)]
    public class SponsorController(ISponsorService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sponsors of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sponsors page (logo cards with search, sort and paging).
        /// Request Flow: Client API GET -> SponsorController.GetSponsors() -> ISponsorService.GetSponsorListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.GetSponsorListAsync().
        /// Response Details: Standard ResultArgs holding an EventContentPage of SponsorResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Sponsors feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSponsors)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.GetSponsorsSummary, Description = EventSwaggerOperationDocs.Sponsor.GetSponsorsDescription)]
        public async Task<IActionResult> GetSponsors([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetSponsorListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> SponsorController.GetSponsorById() -> ISponsorService.GetSponsorByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.GetSponsorByIdAsync().
        /// Response Details: Standard ResultArgs holding a SponsorResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The sponsor.</returns>
        /// <response code="200">The sponsor.</response>
        /// <response code="403">No right on the Sponsors feature.</response>
        /// <response code="404">No such sponsor of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSponsorById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.GetSponsorByIdSummary, Description = EventSwaggerOperationDocs.Sponsor.GetSponsorByIdDescription)]
        public async Task<IActionResult> GetSponsorById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSponsorByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a sponsor as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on a sponsor card and the edit form (the app loads it as a blob).
        /// Request Flow: Client API GET -> SponsorController.GetSponsorLogo() -> ISponsorService.GetSponsorLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.GetSponsorLogoAsync().
        /// Response Details: The image file (image/png, image/jpeg or image/gif), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Sponsors feature.</response>
        /// <response code="404">No logo for this sponsor in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSponsorLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.GetSponsorLogoSummary, Description = EventSwaggerOperationDocs.Sponsor.GetSponsorLogoDescription)]
        public async Task<IActionResult> GetSponsorLogo([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetSponsorLogoAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Sponsorship Type list of the organisation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The type dropdown of the sponsor form.
        /// Request Flow: Client API GET -> SponsorController.GetSponsorshipTypes() -> ISponsorService.GetSponsorshipTypesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.GetSponsorshipTypesAsync().
        /// Response Details: Standard ResultArgs holding the list of EventLookupResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The sponsorship types.</returns>
        /// <response code="200">The list.</response>
        /// <response code="403">No right on the Sponsors feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetSponsorshipTypes)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.GetSponsorshipTypesSummary, Description = EventSwaggerOperationDocs.Sponsor.GetSponsorshipTypesDescription)]
        public async Task<IActionResult> GetSponsorshipTypes([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetSponsorshipTypesAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a sponsor to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> SponsorController.SaveSponsor() -> ISponsorService.AddSponsorAsync() -> Database.
        /// Validation Details: SponsorDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.AddSponsorAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The new sponsor identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Sponsors feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or the Sponsors module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveSponsor)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.SaveSponsorSummary, Description = EventSwaggerOperationDocs.Sponsor.SaveSponsorDescription)]
        public async Task<IActionResult> SaveSponsor([FromQuery] int eventId, [FromBody] SponsorDTO input)
        {
            return ApiResultArgs(await service.AddSponsorAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the logo of a sponsor, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo field of the sponsor form (sent after the sponsor is saved).
        /// Request Flow: Client API POST (multipart, part "file") -> SponsorController.UploadSponsorLogo() -> ISponsorService.UploadSponsorLogoAsync() -> Database and file folder.
        /// Validation Details: EventLogoDTOValidator runs before the action (type, signature, size); FeatureAccessFilter checks Read/Write on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.UploadSponsorLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The file is missing, too large or not a PNG, JPEG or GIF image.</response>
        /// <response code="403">No Read/Write right on the Sponsors feature.</response>
        /// <response code="404">No such sponsor of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Sponsors module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.UploadSponsorLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.UploadSponsorLogoSummary, Description = EventSwaggerOperationDocs.Sponsor.UploadSponsorLogoDescription)]
        public async Task<IActionResult> UploadSponsorLogo([FromQuery] int eventId, [FromQuery] int id, [FromForm] EventLogoDTO input)
        {
            return ApiResultArgs(await service.UploadSponsorLogoAsync(eventId, id, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> SponsorController.UpdateSponsor() -> ISponsorService.UpdateSponsorAsync() -> Database.
        /// Validation Details: SponsorDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.UpdateSponsorAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Sponsors feature.</response>
        /// <response code="404">No such sponsor of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Sponsors module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateSponsor)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.UpdateSponsorSummary, Description = EventSwaggerOperationDocs.Sponsor.UpdateSponsorDescription)]
        public async Task<IActionResult> UpdateSponsor([FromQuery] int eventId, [FromQuery] int id, [FromBody] SponsorDTO input)
        {
            return ApiResultArgs(await service.UpdateSponsorAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a sponsor card.
        /// Request Flow: Client API DELETE -> SponsorController.DeleteSponsor() -> ISponsorService.DeleteSponsorAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.DeleteSponsorAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Sponsors feature.</response>
        /// <response code="404">No such sponsor of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Sponsors module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSponsor)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.DeleteSponsorSummary, Description = EventSwaggerOperationDocs.Sponsor.DeleteSponsorDescription)]
        public async Task<IActionResult> DeleteSponsor([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSponsorAsync(eventId, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the logo field.
        /// Request Flow: Client API DELETE -> SponsorController.DeleteSponsorLogo() -> ISponsorService.DeleteSponsorLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Sponsors feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISponsorService.DeleteSponsorLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Sponsors feature.</response>
        /// <response code="404">No such sponsor of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Sponsors module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteSponsorLogo)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Sponsor.DeleteSponsorLogoSummary, Description = EventSwaggerOperationDocs.Sponsor.DeleteSponsorLogoDescription)]
        public async Task<IActionResult> DeleteSponsorLogo([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSponsorLogoAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
