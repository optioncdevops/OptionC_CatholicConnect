namespace CatholicConnect.Diocese.API.Controllers.CongregationReport
{
    /// <summary>
    /// API controller of the Congregation Report of the signed-in user's diocese in the Diocese microservice (Religious Congregations RC9, menu "Reports" > "Congregation Report",
    /// feature 37, which replaced the Institute Report): the summary per congregation, the religious away and overdue, the temporary assignments ending, the houses and the works of
    /// every congregation present in the diocese, both types (a Type filter). Every report is a paged read; nothing is written.
    /// Service Responsibility:
    /// - ICongregationReportService answers each report from the diocese of the token; the right on feature 37 is checked per action by FeatureAccess, like the other reports.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationReport.ControllerDescription)]
    public class CongregationReportController(ICongregationReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report: one row per congregation present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Summary tab of the Congregation Report.
        /// Request Flow: Client API GET -> CongregationReportController.GetSummary() -> ICongregationReportService.GetSummaryListAsync() -> Database.
        /// Validation Details: CongregationSummaryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 37.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationReportService.GetSummaryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetSummary)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationReport.GetSummarySummary, Description = DioceseSwaggerOperationDocs.CongregationReport.GetSummaryDescription)]
        public async Task<IActionResult> GetSummary([FromQuery] CongregationSummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetSummaryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the religious away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Away &amp; Overdue tab of the Congregation Report.
        /// Request Flow: Client API GET -> CongregationReportController.GetAwayMembers() -> ICongregationReportService.GetAwayMemberListAsync() -> Database.
        /// Validation Details: CongregationAwayQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 37.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationReportService.GetAwayMemberListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAwayMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetAwayMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationReport.GetAwayMembersSummary, Description = DioceseSwaggerOperationDocs.CongregationReport.GetAwayMembersDescription)]
        public async Task<IActionResult> GetAwayMembers([FromQuery] CongregationAwayQueryDTO query)
        {
            return ApiResultArgs(await service.GetAwayMemberListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the temporary assignments ending within the window or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Assignments Ending tab of the Congregation Report.
        /// Request Flow: Client API GET -> CongregationReportController.GetAssignmentsEnding() -> ICongregationReportService.GetAssignmentEndingListAsync() -> Database.
        /// Validation Details: CongregationAssignmentEndingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 37.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationReportService.GetAssignmentEndingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAssignmentEndingResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetAssignmentsEnding)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationReport.GetAssignmentsEndingSummary, Description = DioceseSwaggerOperationDocs.CongregationReport.GetAssignmentsEndingDescription)]
        public async Task<IActionResult> GetAssignmentsEnding([FromQuery] CongregationAssignmentEndingQueryDTO query)
        {
            return ApiResultArgs(await service.GetAssignmentEndingListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the houses of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Houses tab of the Congregation Report.
        /// Request Flow: Client API GET -> CongregationReportController.GetHouses() -> ICongregationReportService.GetHouseListAsync() -> Database.
        /// Validation Details: CongregationPlaceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 37.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationReportService.GetHouseListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationHouseReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetHouses)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationReport.GetHousesSummary, Description = DioceseSwaggerOperationDocs.CongregationReport.GetHousesDescription)]
        public async Task<IActionResult> GetHouses([FromQuery] CongregationPlaceQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the works of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Works tab of the Congregation Report.
        /// Request Flow: Client API GET -> CongregationReportController.GetWorks() -> ICongregationReportService.GetWorkListAsync() -> Database.
        /// Validation Details: CongregationPlaceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 37.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationReportService.GetWorkListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationWorkReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(DioceseFeature.CongregationReport)]
        [ActionName(ApiActionName.Diocese.GetWorks)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationReport.GetWorksSummary, Description = DioceseSwaggerOperationDocs.CongregationReport.GetWorksDescription)]
        public async Task<IActionResult> GetWorks([FromQuery] CongregationPlaceQueryDTO query)
        {
            return ApiResultArgs(await service.GetWorkListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
