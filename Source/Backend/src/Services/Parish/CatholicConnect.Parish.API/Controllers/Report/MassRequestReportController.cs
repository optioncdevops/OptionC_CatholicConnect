namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the mass request report of the Parish microservice (menu "Mass Requests" under the reports, feature 75): the list, the print payload and
    /// the Excel export of the mass requests of the signed-in parish (the legacy report procedure ignored the parish and the controller was anonymous). Every
    /// action is a read and needs Read Only or Read/Write on the feature.
    /// Service Responsibility:
    /// - IMassRequestService builds the rows, the letterhead and the workbook and returns ResultArgs; the parish is the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MassRequestReport)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MassRequestReport.ControllerDescription)]
    public class MassRequestReportController(IMassRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the mass request report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass Request Report page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> MassRequestReportController.GetMassRequestReport() -> IMassRequestService.GetReportAsync() -> Database.
        /// Validation Details: MassRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Mass Request report.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.GetReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MassRequestListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Mass Request report.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassRequestReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequestReport.GetMassRequestReportSummary, Description = ParishSwaggerOperationDocs.MassRequestReport.GetMassRequestReportDescription)]
        public async Task<IActionResult> GetMassRequestReport([FromQuery] MassRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns every row of the mass request report with the parish letterhead, for printing.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Mass Request Report page.
        /// Request Flow: Client API GET -> MassRequestReportController.PrintMassRequestReport() -> IMassRequestService.PrintReportAsync() -> Database.
        /// Validation Details: MassRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Mass Request report.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.PrintReportAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, the sort and the filters.</param>
        /// <returns>The print payload.</returns>
        /// <response code="200">The print payload.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Mass Request report.</response>
        /// <response code="422">Too many rows to print.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintMassRequestReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequestReport.PrintMassRequestReportSummary, Description = ParishSwaggerOperationDocs.MassRequestReport.PrintMassRequestReportDescription)]
        public async Task<IActionResult> PrintMassRequestReport([FromQuery] MassRequestQueryDTO query)
        {
            return ApiResultArgs(await service.PrintReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the mass request report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Excel button of the Mass Request Report page.
        /// Request Flow: Client API GET -> MassRequestReportController.ExportMassRequestReport() -> IMassRequestService.ExportReportAsync() -> Database.
        /// Validation Details: MassRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Mass Request report.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassRequestService.ExportReportAsync().
        /// Response Details: The workbook file with status 200, or a ResultArgs with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, the sort and the filters.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Mass Request report.</response>
        /// <response code="422">Too many rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportMassRequestReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassRequestReport.ExportMassRequestReportSummary, Description = ParishSwaggerOperationDocs.MassRequestReport.ExportMassRequestReportDescription)]
        public async Task<IActionResult> ExportMassRequestReport([FromQuery] MassRequestQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
