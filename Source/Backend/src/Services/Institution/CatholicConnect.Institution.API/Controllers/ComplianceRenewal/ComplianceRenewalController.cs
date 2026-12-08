namespace CatholicConnect.Institution.API.Controllers.ComplianceRenewal
{
    /// <summary>
    /// API controller of the Compliance Renewals page and its dashboard card in the Institution portal (Institutions phase IN5). Every action needs an Institution token for an
    /// institution and the Compliance Renewals right (feature 6); the institution comes from the token, never from the request. Read only.
    /// Service Responsibility:
    /// - IComplianceRenewalService reads the items to renew and the card counts and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.ComplianceRenewals)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.ComplianceRenewal.ControllerDescription)]
    public class ComplianceRenewalController(IComplianceRenewalService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items to renew.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals list.
        /// Request Flow: Client API GET -> ComplianceRenewalController.GetComplianceRenewals() -> IComplianceRenewalService.GetListAsync() -> Database.
        /// Validation Details: ComplianceRenewalQueryDTOValidator runs before the action; FeatureAccessFilter checks the Compliance Renewals right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IComplianceRenewalService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ComplianceRenewalResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The window, the kind, paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Compliance Renewals.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetComplianceRenewals)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.ComplianceRenewal.GetComplianceRenewalsSummary, Description = InstitutionSwaggerOperationDocs.ComplianceRenewal.GetComplianceRenewalsDescription)]
        public async Task<IActionResult> GetComplianceRenewals([FromQuery] ComplianceRenewalQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the counts of the Compliance Renewals dashboard card.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals card of the Dashboard.
        /// Request Flow: Client API GET -> ComplianceRenewalController.GetComplianceSummary() -> IComplianceRenewalService.GetSummaryAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Compliance Renewals right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IComplianceRenewalService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a ComplianceSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Compliance Renewals.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetComplianceSummary)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.ComplianceRenewal.GetComplianceSummarySummary, Description = InstitutionSwaggerOperationDocs.ComplianceRenewal.GetComplianceSummaryDescription)]
        public async Task<IActionResult> GetComplianceSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
