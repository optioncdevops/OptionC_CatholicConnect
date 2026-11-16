namespace CatholicConnect.Event.API.Controllers.CheckIn
{
    /// <summary>
    /// API controller for the check-in of the attendees of an event of the signed-in user's parish: the list with the check-in status, the scan box (by attendee code),
    /// the row action and its undo. Every action needs a signed-in staff user with the right on the Check-In feature: Read Only may read, Read/Write may also check in.
    /// Service Responsibility:
    /// - ICheckInService applies the business rules and returns ResultArgs; the staff user who checks in is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.CheckIn)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.CheckIn.ControllerDescription)]
    public class CheckInController(ICheckInService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event for the check-in page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check-In page list (check-in status and ticket filters, search, sort and paging).
        /// Request Flow: Client API GET -> CheckInController.GetCheckIns() -> ICheckInService.GetCheckInListAsync() -> Database.
        /// Validation Details: AttendeeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Check-In feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICheckInService.GetCheckInListAsync().
        /// Response Details: Standard ResultArgs holding an AttendeePage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Check-In feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetCheckIns)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.CheckIn.GetCheckInsSummary, Description = EventSwaggerOperationDocs.CheckIn.GetCheckInsDescription)]
        public async Task<IActionResult> GetCheckIns([FromQuery] AttendeeQueryDTO query)
        {
            return ApiResultArgs(await service.GetCheckInListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks in the attendee of an event whose code was scanned or typed.
        /// </summary>
        /// <remarks>
        /// Purpose: The scan box (a keyboard-wedge scanner types the code, decision P6-6).
        /// Request Flow: Client API POST -> CheckInController.CheckIn() -> ICheckInService.CheckInAsync() -> Database.
        /// Validation Details: CheckInDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Check-In feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICheckInService.CheckInAsync().
        /// Response Details: Standard ResultArgs holding the AttendeeRow with status 200 (or 409 when already checked in), or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee code.</param>
        /// <returns>The attendee.</returns>
        /// <response code="200">Checked in.</response>
        /// <response code="400">The code is missing or not 1 to 12 letters or digits.</response>
        /// <response code="403">No Read/Write right on the Check-In feature.</response>
        /// <response code="404">No attendee of the event has this code.</response>
        /// <response code="409">The attendee is already checked in, or the event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.CheckIn)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.CheckIn.CheckInSummary, Description = EventSwaggerOperationDocs.CheckIn.CheckInDescription)]
        public async Task<IActionResult> CheckIn([FromQuery] int eventId, [FromBody] CheckInDTO input)
        {
            return ApiResultArgs(await service.CheckInAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Checks in one attendee of an event from the list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check In row action.
        /// Request Flow: Client API PUT -> CheckInController.CheckInAttendee() -> ICheckInService.CheckInAttendeeAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Check-In feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICheckInService.CheckInAttendeeAsync().
        /// Response Details: Standard ResultArgs holding the AttendeeRow with status 200 (or 409 when already checked in), or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The attendee.</returns>
        /// <response code="200">Checked in.</response>
        /// <response code="403">No Read/Write right on the Check-In feature.</response>
        /// <response code="404">No such attendee of the event in the parish.</response>
        /// <response code="409">The attendee is already checked in, or the event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.CheckInAttendee)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.CheckIn.CheckInAttendeeSummary, Description = EventSwaggerOperationDocs.CheckIn.CheckInAttendeeDescription)]
        public async Task<IActionResult> CheckInAttendee([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.CheckInAttendeeAsync(eventId, id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Clears the check-in of one attendee of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Undo Check-In row action.
        /// Request Flow: Client API PUT -> CheckInController.UndoCheckIn() -> ICheckInService.UndoCheckInAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Check-In feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICheckInService.UndoCheckInAsync().
        /// Response Details: Standard ResultArgs holding the AttendeeRow with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The attendee.</returns>
        /// <response code="200">Check-in undone.</response>
        /// <response code="403">No Read/Write right on the Check-In feature.</response>
        /// <response code="404">No such attendee of the event in the parish.</response>
        /// <response code="409">The attendee is not checked in, or the event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UndoCheckIn)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.CheckIn.UndoCheckInSummary, Description = EventSwaggerOperationDocs.CheckIn.UndoCheckInDescription)]
        public async Task<IActionResult> UndoCheckIn([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.UndoCheckInAsync(eventId, id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
