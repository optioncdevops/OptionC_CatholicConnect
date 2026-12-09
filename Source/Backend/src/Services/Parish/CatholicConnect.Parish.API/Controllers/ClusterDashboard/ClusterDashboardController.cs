namespace CatholicConnect.Parish.API.Controllers.ClusterDashboard
{
    /// <summary>
    /// API controller for the Cluster Dashboard of the Parish microservice (menu "Cluster Dashboard", feature 129): the cumulative figures of the parishes of the cluster
    /// the signed-in user's parish belongs to. Every action needs a signed-in user with a right on the feature, which the access check gives only while the user's own
    /// parish is in a live cluster (reading is the only action).
    /// Service Responsibility:
    /// - IClusterDashboardService returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.ClusterDashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ClusterDashboard.ControllerDescription)]
    public class ClusterDashboardController(IClusterDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Cluster Dashboard of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cluster Dashboard page (the dashboard and the consolidated reports).
        /// Request Flow: Client API GET -> ClusterDashboardController.GetClusterDashboard() -> IClusterDashboardService.GetClusterDashboardAsync() -> Database.
        /// Validation Details: ClusterDashboardQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterDashboardService.GetClusterDashboardAsync().
        /// Response Details: Standard ResultArgs holding a ClusterDashboardResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The parish filter and the period.</param>
        /// <returns>The dashboard.</returns>
        /// <response code="200">The dashboard.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature, or the parish is in no cluster.</response>
        /// <response code="404">The parish is in no cluster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetClusterDashboard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ClusterDashboard.GetClusterDashboardSummary, Description = ParishSwaggerOperationDocs.ClusterDashboard.GetClusterDashboardDescription)]
        public async Task<IActionResult> GetClusterDashboard([FromQuery] ClusterDashboardQueryDTO query)
        {
            return ApiResultArgs(await service.GetClusterDashboardAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
