namespace CatholicConnect.Diocese.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the Dashboard of the signed-in user's diocese in the Diocese microservice (menu feature "Dashboard", the landing page: any right reads it).
    /// Service Responsibility:
    /// - IDashboardService returns the counts, the birthdays, the jubilees, the Bishop's message and the latest announcements of the diocese of the token; the birthdays and the jubilees are only
    ///   returned to a role that may open a people page.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Dashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Dashboard page.
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDashboard)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = DioceseSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
