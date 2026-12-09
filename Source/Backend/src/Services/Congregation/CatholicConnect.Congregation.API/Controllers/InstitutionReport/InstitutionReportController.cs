namespace CatholicConnect.Congregation.API.Controllers.InstitutionReport
{
    /// <summary>
    /// API controller of the Institutions report and the Institutions dashboard card of the Congregation portal (Institutions phase IN4, the Institution Report page of the Institutions menu, feature 8, Provincial only): the institutions the signed-in congregation owns through the presences of its scope (Congregation.fn_PortalScope). Every action
    /// reads; nothing is written.
    /// Service Responsibility:
    /// - IInstitutionReportService (DPCommon) answers from the scope of the token, never from the query; FeatureAccess checks the right on the Institutions menu (feature 8, Provincial only).
    /// </summary>
    /// <param name="service">The service of the controller.</param>
    [Authorize]
    [FeatureAccess(CongregationFeature.Institutions, ProvincialOnly = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.InstitutionReport.ControllerDescription)]
    public class InstitutionReportController(IInstitutionReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Institutions report (server-side paging, search by name or code prefix, sort, owner kind, type, located-in parish, status and parish relation filters).
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions report page; its export reads every page of the same filtered list.
        /// Request Flow: Client API GET -> InstitutionReportController.GetInstitutionReport() -> IInstitutionReportService.GetReportAsync() -> Database.
        /// Validation Details: InstitutionReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Institutions menu (feature 8, Provincial only).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionReportService.GetReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionReportRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">No right on the menu entry, or not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetInstitutionReport)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportSummary, Description = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportDescription)]
        public async Task<IActionResult> GetInstitutionReport([FromQuery] InstitutionReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the counts of the Institutions card of the dashboard: total, active, closed, by owner kind, by type (the top types and Other) and, on the Parish portal, owned,
        /// located in and supported.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions card of the dashboard.
        /// Request Flow: Client API GET -> InstitutionReportController.GetInstitutionReportSummary() -> IInstitutionReportService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu (feature 8, Provincial only).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionReportService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionReportSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">No right on the menu entry, or not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetInstitutionReportSummary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportSummarySummary, Description = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportSummaryDescription)]
        public async Task<IActionResult> GetInstitutionReportSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the filter lists of the Institutions report: the active institution types and the parishes of the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type and Located In Parish filters of the Institutions report.
        /// Request Flow: Client API GET -> InstitutionReportController.GetInstitutionReportOptions() -> IInstitutionReportService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu (feature 8, Provincial only).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionReportService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionReportOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">No right on the menu entry, or not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetInstitutionReportOptions)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportOptionsSummary, Description = CongregationSwaggerOperationDocs.InstitutionReport.GetInstitutionReportOptionsDescription)]
        public async Task<IActionResult> GetInstitutionReportOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
