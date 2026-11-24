namespace CatholicConnect.Congregation.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller of the dashboard of the Congregation portal (Religious Congregations RC6). Every action needs a Congregation token (a staff token is refused) and an
    /// active congregation account, checked fresh by FeatureAccessFilter.
    /// Service Responsibility:
    /// - IDashboardService returns the counts in the token's scope as ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Dashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts of the signed-in account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the portal.
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetDashboard)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = CongregationSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
