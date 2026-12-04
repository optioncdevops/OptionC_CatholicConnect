namespace CatholicConnect.Event.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the staff dashboard and the events calendar of the parish. Every action needs a signed-in staff user and the right of its own page (test report D59):
    /// the figures need the Home right and the calendar the Events Calendar right, so a role with None on a page gets 403 and no data.
    /// Service Responsibility:
    /// - IDashboardService applies the business rules and returns ResultArgs; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the figures of the dashboard of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page (events by phase, attendees, bookings, revenue, checklist tasks and the next events).
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Home right (Read Only or Read/Write; None answers 403). DashboardQueryDTOValidator runs first: the year and the month come together or not at all, the year is 2000 to 2100 and the month 1 to 12.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The optional month filter (year and month together).</param>
        /// <returns>The dashboard figures.</returns>
        /// <response code="200">The figures.</response>
        /// <response code="400">Only one of year and month was given, or a value is out of range.</response>
        /// <response code="401">Not signed in.</response>
        /// <response code="403">The role has no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(EventFeature.Home)]
        [ActionName(ApiActionName.Event.GetDashboard)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = EventSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard([FromQuery] DashboardQueryDTO query)
        {
            return ApiResultArgs(await service.GetDashboardAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the events of the signed-in user's parish that overlap a window of dates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Calendar page.
        /// Request Flow: Client API GET -> DashboardController.GetCalendar() -> IDashboardService.GetCalendarAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Events Calendar right (Read Only or Read/Write; None answers 403). CalendarQueryDTOValidator runs before the action (both dates, end not before start, at most 62 days).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding a list of CalendarEventResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The window of dates and the optional event type.</param>
        /// <returns>The calendar entries.</returns>
        /// <response code="200">The entries.</response>
        /// <response code="400">The window is invalid.</response>
        /// <response code="401">Not signed in.</response>
        /// <response code="403">The role has no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(EventFeature.EventsCalendar)]
        [ActionName(ApiActionName.Event.GetCalendar)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Dashboard.GetCalendarSummary, Description = EventSwaggerOperationDocs.Dashboard.GetCalendarDescription)]
        public async Task<IActionResult> GetCalendar([FromQuery] CalendarQueryDTO query)
        {
            return ApiResultArgs(await service.GetCalendarAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
