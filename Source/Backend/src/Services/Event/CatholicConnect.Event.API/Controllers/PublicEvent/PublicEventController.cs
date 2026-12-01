namespace CatholicConnect.Event.API.Controllers.PublicEvent
{
    /// <summary>
    /// API controller of the public event portal in the Event microservice. Anonymous on purpose: these reads are what a visitor sees before signing in (the legacy
    /// registration landing, ticket picker and find-events pages); only public events (registration enabled) answer data (decision P5-6), and nothing personal is
    /// returned (no e-mail of a speaker, no amount of a sponsor).
    /// Service Responsibility:
    /// - IPublicEventService applies the rules and returns ResultArgs.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(PublicRateLimit.PublicPolicy)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.PublicEvent.ControllerDescription)]
    public class PublicEventController(IPublicEventService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the public events that have not ended and are not Completed.
        /// </summary>
        /// <remarks>
        /// Purpose: The find-events page.
        /// Request Flow: Client API GET -> PublicEventController.GetEvents() -> IPublicEventService.GetEventListAsync() -> Database.
        /// Validation Details: PublicEventQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetEventListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PublicEventListResult with status 200, or 400, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEvents)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetEventsSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetEventsDescription)]
        public async Task<IActionResult> GetEvents([FromQuery] PublicEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetEventListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the public page of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages.
        /// Request Flow: Client API GET -> PublicEventController.GetEvent() -> IPublicEventService.GetEventAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetEventAsync().
        /// Response Details: Standard ResultArgs holding a PublicEventResult with status 200, or 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The event.</returns>
        /// <response code="200">The event.</response>
        /// <response code="404">The event is not public.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetEventSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetEventDescription)]
        public async Task<IActionResult> GetEvent([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Turns the encrypted link of a public event back into its event identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages open from an address that carries an encrypted token (the e value), not the identifier.
        /// Request Flow: Client API GET -> PublicEventController.ResolveLink() -> IPublicEventService.ResolveLinkAsync() -> IPublicLinkProtector.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.ResolveLinkAsync().
        /// Response Details: Standard ResultArgs holding a PublicLinkResult with status 200, or 404 for a token that is not valid.
        /// </remarks>
        /// <param name="token">The encrypted token of the link.</param>
        /// <returns>The event identifier.</returns>
        /// <response code="200">The event identifier.</response>
        /// <response code="404">The token is not valid.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.ResolveLink)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.ResolveLinkSummary, Description = EventSwaggerOperationDocs.PublicEvent.ResolveLinkDescription)]
        public async Task<IActionResult> ResolveLink([FromQuery] string token)
        {
            return ApiResultArgs(await service.ResolveLinkAsync(token), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ticket picker of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The tickets with what is left and their offers of today.
        /// Request Flow: Client API GET -> PublicEventController.GetTickets() -> IPublicEventService.GetTicketsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetTicketsAsync().
        /// Response Details: Standard ResultArgs holding a PublicTicketPage with status 200, or 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The tickets.</returns>
        /// <response code="200">The tickets.</response>
        /// <response code="404">The event is not public.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTickets)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetTicketsSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetTicketsDescription)]
        public async Task<IActionResult> GetTickets([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetTicketsAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Prices one order of a ticket of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The running total of the ticket picker.
        /// Request Flow: Client API GET -> PublicEventController.GetPricePreview() -> IPublicEventService.GetPricePreviewAsync() -> Database.
        /// Validation Details: PricePreviewQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetPricePreviewAsync().
        /// Response Details: Standard ResultArgs holding a PricePreviewResult with status 200, or 400, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview.</returns>
        /// <response code="200">The preview.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="404">The ticket is not of a public event.</response>
        /// <response code="422">The quantity is outside the tickets per order.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetPricePreview)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetPricePreviewSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetPricePreviewDescription)]
        public async Task<IActionResult> GetPricePreview([FromQuery] PricePreviewQueryDTO query)
        {
            return ApiResultArgs(await service.GetPricePreviewAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the registration form of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The attendee questions of the checkout.
        /// Request Flow: Client API GET -> PublicEventController.GetRegistrationForm() -> IPublicEventService.GetRegistrationFormAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetRegistrationFormAsync().
        /// Response Details: Standard ResultArgs holding a PublicRegistrationFormResult with status 200, or 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="404">The event is not public.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRegistrationForm)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetRegistrationFormSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetRegistrationFormDescription)]
        public async Task<IActionResult> GetRegistrationForm([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetRegistrationFormAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a public image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The images of the landing page.
        /// Request Flow: Client API GET -> PublicEventController.GetEventFile() -> IPublicEventService.GetEventFileAsync() -> Database and the file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetEventFileAsync().
        /// Response Details: The image bytes with their content type, or a ResultArgs with 404 or 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image (1 event image, 2 organizer logo, 3 speaker logo, 4 sponsor logo, 5 photo).</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier (not read for the organizer logo).</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No such public image.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventFile)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetEventFileSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetEventFileDescription)]
        public async Task<IActionResult> GetEventFile([FromQuery] int eventId, [FromQuery] PublicFileKind kind, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetEventFileAsync(eventId, kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the countries for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country select of the sign-up form.
        /// Request Flow: Client API GET -> PublicEventController.GetCountries() -> IPublicEventService.GetCountryListAsync() -> Database.
        /// Validation Details: CountryQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetCountryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CountryResult with status 200, or 400, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetCountries)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetCountriesSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetCountriesDescription)]
        public async Task<IActionResult> GetCountries([FromQuery] CountryQueryDTO query)
        {
            return ApiResultArgs(await service.GetCountryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the states of a country for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The State select of the sign-up form.
        /// Request Flow: Client API GET -> PublicEventController.GetStates() -> IPublicEventService.GetStateListAsync() -> Database.
        /// Validation Details: StateQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetStateListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StateResult with status 200, or 400, 500.
        /// </remarks>
        /// <param name="query">The country, the paging and the search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetStates)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetStatesSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetStatesDescription)]
        public async Task<IActionResult> GetStates([FromQuery] StateQueryDTO query)
        {
            return ApiResultArgs(await service.GetStateListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the people in charge of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The contacts block of the landing page.
        /// Request Flow: Client API GET -> PublicEventController.GetEventContacts() -> IPublicEventService.GetEventContactsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.GetEventContactsAsync().
        /// Response Details: Standard ResultArgs holding a list of PublicContactResult with status 200, or 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The contacts.</returns>
        /// <response code="200">The contacts.</response>
        /// <response code="404">The event is not public.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventContacts)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.GetEventContactsSummary, Description = EventSwaggerOperationDocs.PublicEvent.GetEventContactsDescription)]
        public async Task<IActionResult> GetEventContacts([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventContactsAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a pledge a visitor made on the public event page (Donate Now).
        /// </summary>
        /// <remarks>
        /// Purpose: The Donate Now page of the portal. Nothing is charged; the organiser sees the pledge in the Pledges tab of the Donations page.
        /// Request Flow: Client API POST -> PublicEventController.Donate() -> IPublicEventService.DonateAsync() -> Database.
        /// Validation Details: PledgeDTOValidator runs before the action (names, e-mail address, amount, message and the event). The public rate limit applies, and the procedure refuses a repeat from the same e-mail address within the hour and an hour that already holds 100 pledges of the event.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicEventService.DonateAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 404, 409, 429, 500.
        /// </remarks>
        /// <param name="input">The pledge.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The pledge was recorded.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="404">No such public event.</response>
        /// <response code="409">The event is Completed, takes no donations, raises no funds, or this address pledged just now, or the event is flooded.</response>
        /// <response code="429">Too many requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.Donate)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.PublicEvent.DonateSummary, Description = EventSwaggerOperationDocs.PublicEvent.DonateDescription)]
        public async Task<IActionResult> Donate([FromBody] PledgeDTO input)
        {
            return ApiResultArgs(await service.DonateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
