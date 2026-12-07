namespace CatholicConnect.Seminary.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller of the Dashboard (feature 1): the figures, charts, staff, tasks and recent activity of the entered seminary. Every action needs a Seminary Portal token with an
    /// entered seminary and the right on the feature.
    /// Service Responsibility:
    /// - IDashboardService reads the Dashboard and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Dashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Dashboard of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard page.
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Dashboard.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The Dashboard.</returns>
        /// <response code="200">The Dashboard.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetDashboard)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = SeminarySwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
