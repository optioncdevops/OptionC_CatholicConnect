namespace CatholicConnect.Congregation.API.Controllers.InstitutionCompliance
{
    /// <summary>
    /// API controller of the Safe Environment Compliance report of the Congregation portal (Institutions phase IN5): the active institutions of the signed-in user's scope (the scope of
    /// the Institutions report, script 733) with the counts of their current staff by safe-environment status. Counts only, no names. Every action reads; nothing is written.
    /// Service Responsibility:
    /// - IInstitutionComplianceService (DPCommon) answers from the scope of the token, never from the query; FeatureAccess checks the right of the Institutions report
    ///   (the Institutions right, feature 8, Provincial only).
    /// </summary>
    /// <param name="service">The service of the controller.</param>
    [Authorize]
    [FeatureAccess(CongregationFeature.Institutions, ProvincialOnly = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.InstitutionCompliance.ControllerDescription)]
    public class InstitutionComplianceController(IInstitutionComplianceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Safe Environment Compliance report (server-side paging, search by name or code prefix, sort, owner kind, type and compliance filters).
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment Compliance report page.
        /// Request Flow: Client API GET -> InstitutionComplianceController.GetInstitutionCompliance() -> IInstitutionComplianceService.GetReportAsync() -> Database.
        /// Validation Details: InstitutionComplianceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right of the Institutions report (the Institutions right, feature 8, Provincial only).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionComplianceService.GetReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionComplianceRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetInstitutionCompliance)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.InstitutionCompliance.GetInstitutionComplianceSummary, Description = CongregationSwaggerOperationDocs.InstitutionCompliance.GetInstitutionComplianceDescription)]
        public async Task<IActionResult> GetInstitutionCompliance([FromQuery] InstitutionComplianceQueryDTO query)
        {
            return ApiResultArgs(await service.GetReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the totals of the Safe Environment Compliance report over the whole scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals above the Safe Environment Compliance report.
        /// Request Flow: Client API GET -> InstitutionComplianceController.GetInstitutionComplianceSummary() -> IInstitutionComplianceService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right of the Institutions report (the Institutions right, feature 8, Provincial only).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionComplianceService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionComplianceSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The totals.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetInstitutionComplianceSummary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.InstitutionCompliance.GetInstitutionComplianceSummarySummary, Description = CongregationSwaggerOperationDocs.InstitutionCompliance.GetInstitutionComplianceSummaryDescription)]
        public async Task<IActionResult> GetInstitutionComplianceSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
