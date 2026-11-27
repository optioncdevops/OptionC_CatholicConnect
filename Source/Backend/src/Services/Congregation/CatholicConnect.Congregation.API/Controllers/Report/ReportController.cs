namespace CatholicConnect.Congregation.API.Controllers.Report
{
    /// <summary>
    /// API controller of the reports of the Congregation portal (Religious Congregations RC9): the summary per diocese, the members away and overdue and the temporary assignments
    /// ending, in the scope of the signed-in account (decision RC17: a Provincial sees the congregation or the province, a Local Superior the house and its residents). Every action
    /// needs a Congregation token (a staff token is refused) and an active congregation account, checked fresh by FeatureAccessFilter; both roles may read the reports.
    /// Service Responsibility:
    /// - IReportService returns the pages as ResultArgs; the scope comes from the token, never from the query.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Reports)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Report.ControllerDescription)]
    public class ReportController(IReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report in the token's scope: one row per diocese where the congregation is present.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the portal.
        /// Request Flow: Client API GET -> ReportController.GetSummary() -> IReportService.GetSummaryListAsync() -> Database.
        /// Validation Details: ReportSummaryQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetSummaryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationSummaryResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetSummary)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Report.GetSummarySummary, Description = CongregationSwaggerOperationDocs.Report.GetSummaryDescription)]
        public async Task<IActionResult> GetSummary([FromQuery] ReportSummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetSummaryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members in scope away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the portal.
        /// Request Flow: Client API GET -> ReportController.GetAwayMembers() -> IReportService.GetAwayMemberListAsync() -> Database.
        /// Validation Details: ReportAwayQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetAwayMemberListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAwayMemberResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAwayMembers)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Report.GetAwayMembersSummary, Description = CongregationSwaggerOperationDocs.Report.GetAwayMembersDescription)]
        public async Task<IActionResult> GetAwayMembers([FromQuery] ReportAwayQueryDTO query)
        {
            return ApiResultArgs(await service.GetAwayMemberListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the temporary assignments of the members in scope ending within the window or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the portal.
        /// Request Flow: Client API GET -> ReportController.GetAssignmentsEnding() -> IReportService.GetAssignmentEndingListAsync() -> Database.
        /// Validation Details: ReportAssignmentEndingQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetAssignmentEndingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAssignmentEndingResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAssignmentsEnding)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Report.GetAssignmentsEndingSummary, Description = CongregationSwaggerOperationDocs.Report.GetAssignmentsEndingDescription)]
        public async Task<IActionResult> GetAssignmentsEnding([FromQuery] ReportAssignmentEndingQueryDTO query)
        {
            return ApiResultArgs(await service.GetAssignmentEndingListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
