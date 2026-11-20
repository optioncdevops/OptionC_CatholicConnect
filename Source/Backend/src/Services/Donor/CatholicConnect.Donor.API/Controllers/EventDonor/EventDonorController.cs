namespace CatholicConnect.Donor.API.Controllers.EventDonor
{
    /// <summary>
    /// API controller for the events a donor may see (legacy GetEventInformation, get-explore-event-details and the cover images loaded from the
    /// web root; D-A.36, D-B.6, PHASE.md 1.1 Q7, Q12, Q13): the event cards of the donor's organisations, the event details with the images and
    /// the image files. The cards are Donor only; the details and the images also serve the Admin's read-only view of an event of his
    /// organisation. The caller, his organisation and his role are always those of the token, re-checked on the server by DonorRoleAccessFilter;
    /// an event the caller may not see answers 404.
    /// Service Responsibility:
    /// - IEventDonorService reads the events, sets whether Donate is offered, serves the images and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.EventDonor.ControllerDescription)]
    public class EventDonorController(IEventDonorService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the event cards of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor Events page (menu 306, path /events for a Donor).
        /// Request Flow: Client API GET -> EventDonorController.GetEvents() -> IEventDonorService.GetEventsAsync() -> Database.
        /// Validation Details: EventDonorQueryDTOValidator runs before the action (paging, status 1 to 3).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventDonorService.GetEventsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DonorEventCardResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (event or organisation name prefix), sortBy (organization, name, start), sortDescending, statusId.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventDonor.GetEventsSummary, Description = DonorSwaggerOperationDocs.EventDonor.GetEventsDescription)]
        public async Task<IActionResult> GetEvents([FromQuery] EventDonorQueryDTO query)
        {
            return ApiResultArgs(await service.GetEventsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the details of an event the caller may see, with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Details (/event-details; read only for an Admin).
        /// Request Flow: Client API GET -> EventDonorController.GetEventDetails() -> IEventDonorService.GetEventDetailsAsync() -> Database.
        /// Validation Details: EventDonorKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventDonorService.GetEventDetailsAsync().
        /// Response Details: Standard ResultArgs holding a DonorEventDetailResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">The event (query string).</param>
        /// <returns>The details.</returns>
        /// <response code="200">The details.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither a Donor nor an Admin.</response>
        /// <response code="404">The caller may not see the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor, DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetEventDetails)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventDonor.GetEventDetailsSummary, Description = DonorSwaggerOperationDocs.EventDonor.GetEventDetailsDescription)]
        public async Task<IActionResult> GetEventDetails([FromQuery] EventDonorKeyDTO key)
        {
            return ApiResultArgs(await service.GetEventDetailsAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an image file of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The event images of the donor screens (cards, details, Make Donation).
        /// Request Flow: Client API GET -> EventDonorController.GetImage() -> IEventDonorService.GetImageAsync() -> Database and file folder.
        /// Validation Details: EventDonorImageDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventDonorService.GetImageAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The event and the image (query string).</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither a Donor nor an Admin.</response>
        /// <response code="404">The image is unknown, its event not one the caller may see, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor, DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetImage)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventDonor.GetImageSummary, Description = DonorSwaggerOperationDocs.EventDonor.GetImageDescription)]
        public async Task<IActionResult> GetImage([FromQuery] EventDonorImageDTO key)
        {
            return ApiFileResultArgs(await service.GetImageAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
