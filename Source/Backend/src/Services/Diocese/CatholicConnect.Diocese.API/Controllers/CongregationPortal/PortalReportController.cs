namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the reports of the Congregation portal (Religious Congregations RC9): the summary per diocese, the members away and overdue and the temporary assignments
    /// ending, in the scope of the signed-in account (decision RC17: a Provincial sees the congregation or the province, a Local Superior the house and its residents). Every action
    /// needs a Congregation token (a staff token is refused) and an active congregation account, checked fresh by CongregationAccessFilter; both roles may read the reports.
    /// Service Responsibility:
    /// - IPortalReportService returns the pages as ResultArgs; the scope comes from the token, never from the query.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalReport.ControllerDescription)]
    public class PortalReportController(IPortalReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report in the token's scope: one row per diocese where the congregation is present.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the portal.
        /// Request Flow: Client API GET -> PortalReportController.GetSummary() -> IPortalReportService.GetSummaryListAsync() -> Database.
        /// Validation Details: PortalSummaryQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalReportService.GetSummaryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationSummaryResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSummary)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalReport.GetSummarySummary, Description = DioceseSwaggerOperationDocs.PortalReport.GetSummaryDescription)]
        public async Task<IActionResult> GetSummary([FromQuery] PortalSummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetSummaryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members in scope away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the portal.
        /// Request Flow: Client API GET -> PortalReportController.GetAwayMembers() -> IPortalReportService.GetAwayMemberListAsync() -> Database.
        /// Validation Details: PortalAwayQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalReportService.GetAwayMemberListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAwayMemberResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAwayMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalReport.GetAwayMembersSummary, Description = DioceseSwaggerOperationDocs.PortalReport.GetAwayMembersDescription)]
        public async Task<IActionResult> GetAwayMembers([FromQuery] PortalAwayQueryDTO query)
        {
            return ApiResultArgs(await service.GetAwayMemberListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the temporary assignments of the members in scope ending within the window or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the portal.
        /// Request Flow: Client API GET -> PortalReportController.GetAssignmentsEnding() -> IPortalReportService.GetAssignmentEndingListAsync() -> Database.
        /// Validation Details: PortalAssignmentEndingQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalReportService.GetAssignmentEndingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAssignmentEndingResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window (no congregation type).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssignmentsEnding)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalReport.GetAssignmentsEndingSummary, Description = DioceseSwaggerOperationDocs.PortalReport.GetAssignmentsEndingDescription)]
        public async Task<IActionResult> GetAssignmentsEnding([FromQuery] PortalAssignmentEndingQueryDTO query)
        {
            return ApiResultArgs(await service.GetAssignmentEndingListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
