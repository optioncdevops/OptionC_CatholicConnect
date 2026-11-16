namespace CatholicConnect.Event.API.Controllers.Ticket
{
    /// <summary>
    /// API controller for the tickets of an event: the list, view, ticket types, add, edit and delete of the tickets of an event of the signed-in user's parish.
    /// Every action needs a signed-in user with the right on the Tickets feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ITicketService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Tickets)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Ticket.ControllerDescription)]
    public class TicketController(ITicketService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the tickets of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Tickets page (grid with search, sort and paging).
        /// Request Flow: Client API GET -> TicketController.GetTickets() -> ITicketService.GetTicketListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.GetTicketListAsync().
        /// Response Details: Standard ResultArgs holding a TicketPage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Tickets feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTickets)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.GetTicketsSummary, Description = EventSwaggerOperationDocs.Ticket.GetTicketsDescription)]
        public async Task<IActionResult> GetTickets([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetTicketListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> TicketController.GetTicketById() -> ITicketService.GetTicketByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.GetTicketByIdAsync().
        /// Response Details: Standard ResultArgs holding a TicketResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The ticket.</returns>
        /// <response code="200">The ticket.</response>
        /// <response code="403">No right on the Tickets feature.</response>
        /// <response code="404">No such ticket of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTicketById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.GetTicketByIdSummary, Description = EventSwaggerOperationDocs.Ticket.GetTicketByIdDescription)]
        public async Task<IActionResult> GetTicketById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetTicketByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ticket types of the parish for the ticket form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket Type field (a user with the Tickets right needs it without the Ticket Types right).
        /// Request Flow: Client API GET -> TicketController.GetTicketTypes() -> ITicketService.GetTicketTypesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.GetTicketTypesAsync().
        /// Response Details: Standard ResultArgs holding the list with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The ticket types.</returns>
        /// <response code="200">The ticket types.</response>
        /// <response code="403">No right on the Tickets feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetTicketTypes)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.GetTicketTypesSummary, Description = EventSwaggerOperationDocs.Ticket.GetTicketTypesDescription)]
        public async Task<IActionResult> GetTicketTypes()
        {
            return ApiResultArgs(await service.GetTicketTypesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ticket to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> TicketController.SaveTicket() -> ITicketService.AddTicketAsync() -> Database.
        /// Validation Details: TicketDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.AddTicketAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The new ticket identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Tickets feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The ticket type is used, the event is Completed or the Registration Form module is off.</response>
        /// <response code="422">The ticket type, the sales period, the ticket limit or the capacity rule refuses it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveTicket)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.SaveTicketSummary, Description = EventSwaggerOperationDocs.Ticket.SaveTicketDescription)]
        public async Task<IActionResult> SaveTicket([FromQuery] int eventId, [FromBody] TicketDTO input)
        {
            return ApiResultArgs(await service.AddTicketAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> TicketController.UpdateTicket() -> ITicketService.UpdateTicketAsync() -> Database.
        /// Validation Details: TicketDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.UpdateTicketAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <param name="input">The ticket.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Tickets feature.</response>
        /// <response code="404">No such ticket of the event in the parish.</response>
        /// <response code="409">The ticket type is used, the event is Completed or the Registration Form module is off.</response>
        /// <response code="422">The ticket type, the sales period or the capacity rule refuses it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateTicket)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.UpdateTicketSummary, Description = EventSwaggerOperationDocs.Ticket.UpdateTicketDescription)]
        public async Task<IActionResult> UpdateTicket([FromQuery] int eventId, [FromQuery] int id, [FromBody] TicketDTO input)
        {
            return ApiResultArgs(await service.UpdateTicketAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ticket of an event and its discounts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a ticket row.
        /// Request Flow: Client API DELETE -> TicketController.DeleteTicket() -> ITicketService.DeleteTicketAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Tickets feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ITicketService.DeleteTicketAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The ticket identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Tickets feature.</response>
        /// <response code="404">No such ticket of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Registration Form module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteTicket)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Ticket.DeleteTicketSummary, Description = EventSwaggerOperationDocs.Ticket.DeleteTicketDescription)]
        public async Task<IActionResult> DeleteTicket([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteTicketAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
