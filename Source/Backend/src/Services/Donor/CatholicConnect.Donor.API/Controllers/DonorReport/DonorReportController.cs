namespace CatholicConnect.Donor.API.Controllers.DonorReport
{
    /// <summary>
    /// API controller for the Donor List report and the Top Donor List (legacy getdonor-report and get-top-donor-details, both taking the organisation from the query string, defect 1; D-B.21, D-A.21). Admin only, re-checked on the server by DonorRoleAccessFilter; the organisation is the token's.
    /// Service Responsibility:
    /// - IDonorReportService reads the filter bounds and the pages and builds the Excel exports, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.DonorReport.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin)]
    public class DonorReportController(IDonorReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// The bounds of the Donated Events Count, Funds Donated and Donor's Association filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The bounds of the Donated Events Count, Funds Donated and Donor's Association filters.
        /// Request Flow: Client API GET -> DonorReportController.GetFilters() -> IDonorReportService.GetFiltersAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorReportService.GetFiltersAsync().
        /// Response Details: Standard ResultArgs holding a DonorReportFilterResult with status 200, 401, 403, 500.
        /// </remarks>
        /// <returns>The result.</returns>
        /// <response code="200">The result.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetFilters)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorReport.GetFiltersSummary, Description = DonorSwaggerOperationDocs.DonorReport.GetFiltersDescription)]
        public async Task<IActionResult> GetFilters()
        {
            return ApiResultArgs(await service.GetFiltersAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// The Donor List report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List report.
        /// Request Flow: Client API GET -> DonorReportController.GetList() -> IDonorReportService.GetListAsync() -> Database.
        /// Validation Details: DonorReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorReportService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of DonorReportRowResult with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The result.</returns>
        /// <response code="200">The result.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorReport.GetListSummary, Description = DonorSwaggerOperationDocs.DonorReport.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] DonorReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of the Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Donor List.
        /// Request Flow: Client API GET -> DonorReportController.Export() -> IDonorReportService.ExportAsync() -> Database.
        /// Validation Details: DonorReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorReportService.ExportAsync().
        /// Response Details: The .xlsx file, or a ResultArgs with status 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The file.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="422">More than 10,000 rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Export)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorReport.ExportSummary, Description = DonorSwaggerOperationDocs.DonorReport.ExportDescription)]
        public async Task<IActionResult> Export([FromQuery] DonorReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// The Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: The Top Donor List.
        /// Request Flow: Client API GET -> DonorReportController.GetTopDonors() -> IDonorReportService.GetTopDonorsAsync() -> Database.
        /// Validation Details: TopDonorQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorReportService.GetTopDonorsAsync().
        /// Response Details: Standard ResultArgs holding a TopDonorPagedResult with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The result.</returns>
        /// <response code="200">The result.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetTopDonors)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorReport.GetTopDonorsSummary, Description = DonorSwaggerOperationDocs.DonorReport.GetTopDonorsDescription)]
        public async Task<IActionResult> GetTopDonors([FromQuery] TopDonorQueryDTO query)
        {
            return ApiResultArgs(await service.GetTopDonorsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of the Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Top Donor List.
        /// Request Flow: Client API GET -> DonorReportController.ExportTopDonors() -> IDonorReportService.ExportTopDonorsAsync() -> Database.
        /// Validation Details: TopDonorQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorReportService.ExportTopDonorsAsync().
        /// Response Details: The .xlsx file, or a ResultArgs with status 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The query of the report (paging, search, sort and the filters; an export ignores the page).</param>
        /// <returns>The file.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="422">More than 10,000 rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.ExportTopDonors)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorReport.ExportTopDonorsSummary, Description = DonorSwaggerOperationDocs.DonorReport.ExportTopDonorsDescription)]
        public async Task<IActionResult> ExportTopDonors([FromQuery] TopDonorQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportTopDonorsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
