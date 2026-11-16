namespace CatholicConnect.Event.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the staff dashboard of the parish: one read that answers every figure of the Dashboard page. Every action needs a signed-in staff user; the dashboard is
    /// the home page of every role, so it has no feature right of its own.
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
        /// Validation Details: None; the action has no input.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        /// <response code="200">The figures.</response>
        /// <response code="401">Not signed in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDashboard)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = EventSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
