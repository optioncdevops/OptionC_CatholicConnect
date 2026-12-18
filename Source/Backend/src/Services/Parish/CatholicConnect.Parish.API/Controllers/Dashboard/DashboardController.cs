namespace CatholicConnect.Parish.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the dashboard of the Parish microservice (menu "Dashboard", feature 1): the parish header, the figures and sections the role may read,
    /// the banners. Every action needs a signed-in user with a right on the feature (reading is the only action).
    /// Service Responsibility:
    /// - IDashboardService returns ResultArgs; the parish, the user and the role are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Dashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The dashboard page.
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDashboard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = ParishSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one banner of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner images of the dashboard; the browser never receives a file path.
        /// Request Flow: Client API GET -> DashboardController.GetDashboardBanner() -> IDashboardService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The banner identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such banner in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDashboardBanner)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Dashboard.GetDashboardBannerSummary, Description = ParishSwaggerOperationDocs.Dashboard.GetDashboardBannerDescription)]
        public async Task<IActionResult> GetDashboardBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the clock of the dashboard: the server time and the time zone of the parish's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the dashboard show the parish's own day, whatever the clock and the zone of the browser are.
        /// Request Flow: Client API GET -> DashboardController.GetParishClock() -> IDashboardService.GetParishClockAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetParishClockAsync().
        /// Response Details: Standard ResultArgs holding a ParishClockResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The clock.</returns>
        /// <response code="200">The clock.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishClock)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Dashboard.GetParishClockSummary, Description = ParishSwaggerOperationDocs.Dashboard.GetParishClockDescription)]
        public async Task<IActionResult> GetParishClock()
        {
            return ApiResultArgs(await service.GetParishClockAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
