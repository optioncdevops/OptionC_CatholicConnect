namespace CatholicConnect.Donor.API.Controllers.GroupReport
{
    /// <summary>
    /// API controller for the Donor Groups report (legacy getgroupreport-details, taking the organisation from the query string and listing other organisations' groups, defects 1 and 4; D-B.27). Admin only, re-checked on the server by DonorRoleAccessFilter; the organisation is the token's.
    /// Service Responsibility:
    /// - IGroupReportService reads the picker and the pages and builds the Excel export, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.GroupReport.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin)]
    public class GroupReportController(IGroupReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// The Group filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group filter.
        /// Request Flow: Client API GET -> GroupReportController.GetGroups() -> IGroupReportService.GetGroupsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupReportService.GetGroupsAsync().
        /// Response Details: Standard ResultArgs holding a list of GroupReportPickerResult with status 200, 401, 403, 500.
        /// </remarks>
        /// <returns>The result.</returns>
        /// <response code="200">The result.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroups)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.GroupReport.GetGroupsSummary, Description = DonorSwaggerOperationDocs.GroupReport.GetGroupsDescription)]
        public async Task<IActionResult> GetGroups()
        {
            return ApiResultArgs(await service.GetGroupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// The Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Groups report.
        /// Request Flow: Client API GET -> GroupReportController.GetList() -> IGroupReportService.GetListAsync() -> Database.
        /// Validation Details: GroupReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupReportService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of GroupReportRowResult with status 200, 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The result.</returns>
        /// <response code="200">The result.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">A picked id is not the organisation's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.GroupReport.GetListSummary, Description = DonorSwaggerOperationDocs.GroupReport.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] GroupReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of the Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Donor Groups report.
        /// Request Flow: Client API GET -> GroupReportController.Export() -> IGroupReportService.ExportAsync() -> Database.
        /// Validation Details: GroupReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupReportService.ExportAsync().
        /// Response Details: The .xlsx file, or a ResultArgs with status 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The file.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">A picked id is not the organisation's.</response>
        /// <response code="422">More than 10,000 rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Export)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.GroupReport.ExportSummary, Description = DonorSwaggerOperationDocs.GroupReport.ExportDescription)]
        public async Task<IActionResult> Export([FromQuery] GroupReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
