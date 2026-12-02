namespace CatholicConnect.Event.API.Controllers.Event
{
    /// <summary>
    /// API controller for the events of the Event microservice: the list with its tabs, the form lists, view, add, edit, status, greetings and delete of the
    /// events of the signed-in user's parish. Every action needs a signed-in user with the right on the Events feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IEventService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Events)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.EventControllerDescription)]
    public class EventController(IEventService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events grid with its tabs, search and sort.
        /// Request Flow: Client API GET -> EventController.GetEvents() -> IEventService.GetEventListAsync() -> Database.
        /// Validation Details: EventQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetEventListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EventListSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The tab, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEvents)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.GetEventsSummary, Description = EventSwaggerOperationDocs.Event.GetEventsDescription)]
        public async Task<IActionResult> GetEvents([FromQuery] EventQueryDTO query)
        {
            return ApiResultArgs(await service.GetEventListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one event with its images.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> EventController.GetEventById() -> IEventService.GetEventByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetEventByIdAsync().
        /// Response Details: Standard ResultArgs holding an EventDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The event.</returns>
        /// <response code="200">The event.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.GetEventByIdSummary, Description = EventSwaggerOperationDocs.Event.GetEventByIdDescription)]
        public async Task<IActionResult> GetEventById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetEventByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the event form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the event form in one call.
        /// Request Flow: Client API GET -> EventController.GetEventOptions() -> IEventService.GetEventOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetEventOptionsAsync().
        /// Response Details: Standard ResultArgs holding an EventOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventOptions)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.GetEventOptionsSummary, Description = EventSwaggerOperationDocs.Event.GetEventOptionsDescription)]
        public async Task<IActionResult> GetEventOptions()
        {
            return ApiResultArgs(await service.GetEventOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the coordinator candidates.
        /// </summary>
        /// <remarks>
        /// Purpose: The coordinator select of the event form, searched on the server.
        /// Request Flow: Client API GET -> EventController.GetCoordinators() -> IEventService.GetCoordinatorListAsync() -> Database.
        /// Validation Details: CoordinatorQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.GetCoordinatorListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CoordinatorResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetCoordinators)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.GetCoordinatorsSummary, Description = EventSwaggerOperationDocs.Event.GetCoordinatorsDescription)]
        public async Task<IActionResult> GetCoordinators([FromQuery] CoordinatorQueryDTO query)
        {
            return ApiResultArgs(await service.GetCoordinatorListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> EventController.SaveEvent() -> IEventService.AddEventAsync() -> Database.
        /// Validation Details: EventDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.AddEventAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="409">The name already exists among the events of the parish.</response>
        /// <response code="422">A lookup, the coordinator or a date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.SaveEventSummary, Description = EventSwaggerOperationDocs.Event.SaveEventDescription)]
        public async Task<IActionResult> SaveEvent([FromBody] EventDTO input)
        {
            return ApiResultArgs(await service.AddEventAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Copies an event of the parish with its setup into a new Planned event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Copy action of the event view page.
        /// Request Flow: Client API POST -> EventController.CopyEvent() -> IEventService.CopyEventAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.CopyEventAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Copied.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="422">The parish has no Planned status.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.CopyEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.CopyEventSummary, Description = EventSwaggerOperationDocs.Event.CopyEventDescription)]
        public async Task<IActionResult> CopyEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.CopyEventAsync(id), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> EventController.UpdateEvent() -> IEventService.UpdateEventAsync() -> Database.
        /// Validation Details: EventDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.UpdateEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The event.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The name exists or the event is Completed.</response>
        /// <response code="422">A lookup, the coordinator or a date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.UpdateEventSummary, Description = EventSwaggerOperationDocs.Event.UpdateEventDescription)]
        public async Task<IActionResult> UpdateEvent([FromQuery] int id, [FromBody] EventDTO input)
        {
            return ApiResultArgs(await service.UpdateEventAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the status of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Status buttons of the edit page, including the reopen of a Completed event.
        /// Request Flow: Client API PUT -> EventController.UpdateEventStatus() -> IEventService.UpdateEventStatusAsync() -> Database.
        /// Validation Details: EventStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.UpdateEventStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The status is invalid.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="422">The status is not the parish's, or Completed was chosen before the start.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateEventStatus)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.UpdateEventStatusSummary, Description = EventSwaggerOperationDocs.Event.UpdateEventStatusDescription)]
        public async Task<IActionResult> UpdateEventStatus([FromQuery] int id, [FromBody] EventStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateEventStatusAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates the greetings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Greetings card of the edit page.
        /// Request Flow: Client API PUT -> EventController.UpdateGreetings() -> IEventService.UpdateGreetingsAsync() -> Database.
        /// Validation Details: EventGreetingsDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.UpdateGreetingsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The two greetings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A greeting is too long.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateGreetings)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.UpdateGreetingsSummary, Description = EventSwaggerOperationDocs.Event.UpdateGreetingsDescription)]
        public async Task<IActionResult> UpdateGreetings([FromQuery] int id, [FromBody] EventGreetingsDTO input)
        {
            return ApiResultArgs(await service.UpdateGreetingsAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Archives an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archive icon of the Events grid.
        /// Request Flow: Client API PUT -> EventController.ArchiveEvent() -> IEventService.ArchiveEventAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.ArchiveEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Archived.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.ArchiveEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.ArchiveEventSummary, Description = EventSwaggerOperationDocs.Event.ArchiveEventDescription)]
        public async Task<IActionResult> ArchiveEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.ArchiveEventAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Restores an event of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Restore icon of the Archived tab.
        /// Request Flow: Client API PUT -> EventController.RestoreEvent() -> IEventService.RestoreEventAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.RestoreEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Restored.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.RestoreEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.RestoreEventSummary, Description = EventSwaggerOperationDocs.Event.RestoreEventDescription)]
        public async Task<IActionResult> RestoreEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.RestoreEventAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an event of the parish (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> EventController.DeleteEvent() -> IEventService.DeleteEventAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventService.DeleteEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or in use.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteEvent)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Event.DeleteEventSummary, Description = EventSwaggerOperationDocs.Event.DeleteEventDescription)]
        public async Task<IActionResult> DeleteEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteEventAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
