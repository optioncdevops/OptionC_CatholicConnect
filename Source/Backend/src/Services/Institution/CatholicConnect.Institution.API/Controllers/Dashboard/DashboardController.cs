namespace CatholicConnect.Institution.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller of the Dashboard of the Institution portal (feature 1; Institutions phase IN3 item IN3-7). The action needs an Institution token for an institution and
    /// the Dashboard right (FeatureAccessFilter); a Staff account without it sees only the welcome part of the page, which needs no call.
    /// Service Responsibility:
    /// - IDashboardService reads the counts of the token's institution and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Dashboard)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Dashboard.
        /// Request Flow: Client API GET -> DashboardController.GetDashboard() -> IDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Dashboard right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a DashboardResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on the Dashboard.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetDashboard)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Dashboard.GetDashboardSummary, Description = InstitutionSwaggerOperationDocs.Dashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
