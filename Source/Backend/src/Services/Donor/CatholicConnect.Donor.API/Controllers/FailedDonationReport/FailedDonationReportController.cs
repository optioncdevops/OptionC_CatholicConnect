namespace CatholicConnect.Donor.API.Controllers.FailedDonationReport
{
    /// <summary>
    /// API controller for the Admin Failed Donations report (legacy get-faileddonation-report and get-failed-cheque, taking the organisation from the query string, defect 1; D-B.25, owner Q2). The donor's own Failed Donations stays on GivingController. Admin only, re-checked on the server by DonorRoleAccessFilter; the organisation is the token's.
    /// Service Responsibility:
    /// - IFailedDonationReportService reads the pages and builds the Excel export, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.FailedDonationReport.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin)]
    public class FailedDonationReportController(IFailedDonationReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// The Online Donations and Check Donations tabs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Donations and Check Donations tabs.
        /// Request Flow: Client API GET -> FailedDonationReportController.GetList() -> IFailedDonationReportService.GetListAsync() -> Database.
        /// Validation Details: FailedDonationReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFailedDonationReportService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of FailedDonationReportRowResult with status 200, 400, 401, 403, 500.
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
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.FailedDonationReport.GetListSummary, Description = DonorSwaggerOperationDocs.FailedDonationReport.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] FailedDonationReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of one tab.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of one tab.
        /// Request Flow: Client API GET -> FailedDonationReportController.Export() -> IFailedDonationReportService.ExportAsync() -> Database.
        /// Validation Details: FailedDonationReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFailedDonationReportService.ExportAsync().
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
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.FailedDonationReport.ExportSummary, Description = DonorSwaggerOperationDocs.FailedDonationReport.ExportDescription)]
        public async Task<IActionResult> Export([FromQuery] FailedDonationReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
