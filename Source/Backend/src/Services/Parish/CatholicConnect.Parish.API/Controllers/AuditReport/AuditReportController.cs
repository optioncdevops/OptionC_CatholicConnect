namespace CatholicConnect.Parish.API.Controllers.AuditReport
{
    /// <summary>
    /// API controller for the audit report of the Parish microservice (menu "Audit Report", feature 88): the families registered, the baptisms, the
    /// confirmations and the matrimonies of the parish per year. The action needs a signed-in user with a right on the feature (reading is the only action).
    /// Service Responsibility:
    /// - IAuditReportService returns ResultArgs; the parish is the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.AuditReport)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.AuditReport.ControllerDescription)]
    public class AuditReportController(IAuditReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the parish per year.
        /// </summary>
        /// <remarks>
        /// Purpose: The Audit Report chart and table.
        /// Request Flow: Client API GET -> AuditReportController.GetAuditReport() -> IAuditReportService.GetYearlyAsync() -> Database.
        /// Validation Details: AuditReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuditReportService.GetYearlyAsync().
        /// Response Details: Standard ResultArgs holding one AuditReportYearResult per year with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The years and the category.</param>
        /// <returns>One row per year.</returns>
        /// <response code="200">One row per year (a category not asked is null).</response>
        /// <response code="400">The years or the category are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAuditReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.AuditReport.GetAuditReportSummary, Description = ParishSwaggerOperationDocs.AuditReport.GetAuditReportDescription)]
        public async Task<IActionResult> GetAuditReport([FromQuery] AuditReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetYearlyAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
