namespace CatholicConnect.ParishAcutis.API.Controllers.Dashboard
{
    /// <summary>
    /// API controller for the dashboard of the ParishAcutis microservice: the counts of dioceses and parishes by Customers Type.
    /// The landing page of every signed-in user, so it carries [Authorize] only and no menu feature; it returns counts, never a record.
    /// Service Responsibility:
    /// - IDashboardService returns the counts in ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Dashboard.ControllerDescription)]
    public class DashboardController(IDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts of the dioceses and the parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dashboard cards.
        /// Request Flow: Client API GET -> DashboardController.GetDashboardSummary() -> IDashboardService.GetDashboardSummaryAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDashboardService.GetDashboardSummaryAsync().
        /// Response Details: Standard ResultArgs holding the counts (DashboardSummaryResult) with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The dashboard counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetDashboardSummary)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Dashboard.GetDashboardSummarySummary, Description = ParishAcutisSwaggerOperationDocs.Dashboard.GetDashboardSummaryDescription)]
        public async Task<IActionResult> GetDashboardSummary()
        {
            return ApiResultArgs(await service.GetDashboardSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
