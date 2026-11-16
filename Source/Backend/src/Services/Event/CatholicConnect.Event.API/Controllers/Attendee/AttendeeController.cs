namespace CatholicConnect.Event.API.Controllers.Attendee
{
    /// <summary>
    /// API controller for the attendees of an event: the list, the add and edit forms, staff add, edit and delete, and the Excel import with its template, for an event of
    /// the signed-in user's parish. Every action needs a signed-in staff user with the right on the Attendees feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IAttendeeService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Attendees)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Attendee.ControllerDescription)]
    public class AttendeeController(IAttendeeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Attendees page (filters by ticket, paid or free and check-in status, search, sort and paging).
        /// Request Flow: Client API GET -> AttendeeController.GetAttendees() -> IAttendeeService.GetAttendeeListAsync() -> Database.
        /// Validation Details: AttendeeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.GetAttendeeListAsync().
        /// Response Details: Standard ResultArgs holding an AttendeePage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Attendees feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetAttendees)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.GetAttendeesSummary, Description = EventSwaggerOperationDocs.Attendee.GetAttendeesDescription)]
        public async Task<IActionResult> GetAttendees([FromQuery] AttendeeQueryDTO query)
        {
            return ApiResultArgs(await service.GetAttendeeListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one attendee of an event with the form's questions and tickets, or the blank add form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: Client API GET -> AttendeeController.GetAttendeeById() -> IAttendeeService.GetAttendeeByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.GetAttendeeByIdAsync().
        /// Response Details: Standard ResultArgs holding an AttendeeDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier, or 0 for the blank add form.</param>
        /// <returns>The attendee, the questions and the tickets.</returns>
        /// <response code="200">The detail.</response>
        /// <response code="403">No right on the Attendees feature.</response>
        /// <response code="404">No such attendee of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetAttendeeById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.GetAttendeeByIdSummary, Description = EventSwaggerOperationDocs.Attendee.GetAttendeeByIdDescription)]
        public async Task<IActionResult> GetAttendeeById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAttendeeByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the attendee import template of an event as an Excel file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import (the app loads it as a blob).
        /// Request Flow: Client API GET -> AttendeeController.GetImportTemplate() -> IAttendeeService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.GetImportTemplateAsync().
        /// Response Details: The .xlsx file (AttendeeImportTemplate.xlsx), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The Excel file.</returns>
        /// <response code="200">The Excel file.</response>
        /// <response code="403">No right on the Attendees feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetImportTemplate)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.GetImportTemplateSummary, Description = EventSwaggerOperationDocs.Attendee.GetImportTemplateDescription)]
        public async Task<IActionResult> GetImportTemplate([FromQuery] int eventId)
        {
            return ApiFileResultArgs(await service.GetImportTemplateAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an attendee to an event through a staff booking.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form (decisions P6-2 and P6-4).
        /// Request Flow: Client API POST -> AttendeeController.SaveAttendee() -> IAttendeeService.AddAttendeeAsync() -> Database.
        /// Validation Details: AttendeeDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.AddAttendeeAsync().
        /// Response Details: Standard ResultArgs holding the new attendee id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The new attendee identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Attendees feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">The ticket is not valid, sold out, or an answer is missing or not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveAttendee)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.SaveAttendeeSummary, Description = EventSwaggerOperationDocs.Attendee.SaveAttendeeDescription)]
        public async Task<IActionResult> SaveAttendee([FromQuery] int eventId, [FromBody] AttendeeDTO input)
        {
            return ApiResultArgs(await service.AddAttendeeAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Imports the attendees of an Excel file, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload step of the import (decision P6-7).
        /// Request Flow: Client API POST (multipart, part "file") -> AttendeeController.ImportAttendees() -> IAttendeeService.ImportAttendeesAsync() -> Database.
        /// Validation Details: AttendeeImportDTOValidator runs before the action (type, signature, size, name); FeatureAccessFilter checks Read/Write on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.ImportAttendeesAsync().
        /// Response Details: Standard ResultArgs holding the counts with status 201, the row errors with status 422, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The workbook.</param>
        /// <returns>The counts, or the row errors.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">The file is missing, too large or not an .xlsx workbook.</response>
        /// <response code="403">No Read/Write right on the Attendees feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">The file has errors or does not match the template; nothing was imported.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.ImportAttendees)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.ImportAttendeesSummary, Description = EventSwaggerOperationDocs.Attendee.ImportAttendeesDescription)]
        public async Task<IActionResult> ImportAttendees([FromQuery] int eventId, [FromForm] AttendeeImportDTO input)
        {
            return ApiResultArgs(await service.ImportAttendeesAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names, the e-mail and the answers of an attendee of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form (the ticket never changes).
        /// Request Flow: Client API PUT -> AttendeeController.UpdateAttendee() -> IAttendeeService.UpdateAttendeeAsync() -> Database.
        /// Validation Details: AttendeeBaseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.UpdateAttendeeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The names, the e-mail and the answers.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Attendees feature.</response>
        /// <response code="404">No such attendee of the event in the parish.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">An answer is missing or not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateAttendee)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.UpdateAttendeeSummary, Description = EventSwaggerOperationDocs.Attendee.UpdateAttendeeDescription)]
        public async Task<IActionResult> UpdateAttendee([FromQuery] int eventId, [FromQuery] int id, [FromBody] AttendeeBaseDTO input)
        {
            return ApiResultArgs(await service.UpdateAttendeeAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff-added or imported attendee of an event that is not checked in.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of an attendee row (decision P6-5).
        /// Request Flow: Client API DELETE -> AttendeeController.DeleteAttendee() -> IAttendeeService.DeleteAttendeeAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Attendees feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAttendeeService.DeleteAttendeeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Attendees feature.</response>
        /// <response code="404">No such attendee of the event in the parish.</response>
        /// <response code="409">The event is Completed, the attendee is of a participant booking, or checked in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteAttendee)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Attendee.DeleteAttendeeSummary, Description = EventSwaggerOperationDocs.Attendee.DeleteAttendeeDescription)]
        public async Task<IActionResult> DeleteAttendee([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAttendeeAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
