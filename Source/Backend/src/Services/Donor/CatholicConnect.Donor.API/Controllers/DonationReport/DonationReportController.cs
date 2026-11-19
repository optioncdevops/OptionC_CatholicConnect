namespace CatholicConnect.Donor.API.Controllers.DonationReport
{
    /// <summary>
    /// API controller for the donation reports: Event Based, Organization Based, Donation By Family and Donation By Individuals (legacy getdonation-summary-report, get-orgdonation-summary-report, get-familydonation-report and get-individualdonation-report, all taking the organisation from the query string, defects 1 and 4; D-B.22 to D-B.24). Admin only, re-checked on the server by DonorRoleAccessFilter; the organisation is the token's.
    /// Service Responsibility:
    /// - IDonationReportService reads the pages and builds the Excel exports, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.DonationReport.ControllerDescription)]
    [DonorRoleAccess(DonorRole.Admin)]
    public class DonationReportController(IDonationReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// The Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Based Donation report.
        /// Request Flow: Client API GET -> DonationReportController.GetEventBased() -> IDonationReportService.GetEventBasedAsync() -> Database.
        /// Validation Details: EventBasedReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.GetEventBasedAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of EventBasedReportRowResult with status 200, 400, 401, 403, 404, 500.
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
        [ActionName(ApiActionName.Donor.GetEventBased)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.GetEventBasedSummary, Description = DonorSwaggerOperationDocs.DonationReport.GetEventBasedDescription)]
        public async Task<IActionResult> GetEventBased([FromQuery] EventBasedReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetEventBasedAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of the Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Event Based Donation report.
        /// Request Flow: Client API GET -> DonationReportController.ExportEventBased() -> IDonationReportService.ExportEventBasedAsync() -> Database.
        /// Validation Details: EventBasedReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.ExportEventBasedAsync().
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
        [ActionName(ApiActionName.Donor.ExportEventBased)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.ExportEventBasedSummary, Description = DonorSwaggerOperationDocs.DonationReport.ExportEventBasedDescription)]
        public async Task<IActionResult> ExportEventBased([FromQuery] EventBasedReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportEventBasedAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// The Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Based Donation report.
        /// Request Flow: Client API GET -> DonationReportController.GetOrganizationBased() -> IDonationReportService.GetOrganizationBasedAsync() -> Database.
        /// Validation Details: OrganizationBasedReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.GetOrganizationBasedAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of OrganizationBasedReportRowResult with status 200, 400, 401, 403, 404, 500.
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
        [ActionName(ApiActionName.Donor.GetOrganizationBased)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.GetOrganizationBasedSummary, Description = DonorSwaggerOperationDocs.DonationReport.GetOrganizationBasedDescription)]
        public async Task<IActionResult> GetOrganizationBased([FromQuery] OrganizationBasedReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetOrganizationBasedAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of the Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Organization Based Donation report.
        /// Request Flow: Client API GET -> DonationReportController.ExportOrganizationBased() -> IDonationReportService.ExportOrganizationBasedAsync() -> Database.
        /// Validation Details: OrganizationBasedReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.ExportOrganizationBasedAsync().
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
        [ActionName(ApiActionName.Donor.ExportOrganizationBased)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.ExportOrganizationBasedSummary, Description = DonorSwaggerOperationDocs.DonationReport.ExportOrganizationBasedDescription)]
        public async Task<IActionResult> ExportOrganizationBased([FromQuery] OrganizationBasedReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportOrganizationBasedAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Family.
        /// Request Flow: Client API GET -> DonationReportController.GetFamily() -> IDonationReportService.GetFamilyAsync() -> Database.
        /// Validation Details: FamilyReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.GetFamilyAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of FamilyReportRowResult with status 200, 400, 401, 403, 404, 500.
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
        [ActionName(ApiActionName.Donor.GetFamily)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.GetFamilySummary, Description = DonorSwaggerOperationDocs.DonationReport.GetFamilyDescription)]
        public async Task<IActionResult> GetFamily([FromQuery] FamilyReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of Donation By Family.
        /// Request Flow: Client API GET -> DonationReportController.ExportFamily() -> IDonationReportService.ExportFamilyAsync() -> Database.
        /// Validation Details: FamilyReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.ExportFamilyAsync().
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
        [ActionName(ApiActionName.Donor.ExportFamily)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.ExportFamilySummary, Description = DonorSwaggerOperationDocs.DonationReport.ExportFamilyDescription)]
        public async Task<IActionResult> ExportFamily([FromQuery] FamilyReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportFamilyAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Individuals.
        /// Request Flow: Client API GET -> DonationReportController.GetIndividual() -> IDonationReportService.GetIndividualAsync() -> Database.
        /// Validation Details: IndividualReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.GetIndividualAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of DonationReportRowResult with status 200, 400, 401, 403, 404, 500.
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
        [ActionName(ApiActionName.Donor.GetIndividual)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.GetIndividualSummary, Description = DonorSwaggerOperationDocs.DonationReport.GetIndividualDescription)]
        public async Task<IActionResult> GetIndividual([FromQuery] IndividualReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetIndividualAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Export To Excel of Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of Donation By Individuals.
        /// Request Flow: Client API GET -> DonationReportController.ExportIndividual() -> IDonationReportService.ExportIndividualAsync() -> Database.
        /// Validation Details: IndividualReportQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationReportService.ExportIndividualAsync().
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
        [ActionName(ApiActionName.Donor.ExportIndividual)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonationReport.ExportIndividualSummary, Description = DonorSwaggerOperationDocs.DonationReport.ExportIndividualDescription)]
        public async Task<IActionResult> ExportIndividual([FromQuery] IndividualReportQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportIndividualAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
