namespace CatholicConnect.Report.API.Controllers.Report
{
    /// <summary>
    /// API controller of the Report microservice: lists the reports the signed-in user may run and exports one as a file.
    /// Every endpoint requires a valid staff token; the scope of a report (diocese, parish or organisation) is taken from that token by the service.
    /// Service Responsibility:
    /// - IReportService applies the access checks and returns ResultArgs (with the file for an export).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Report)]
    [SwaggerTag(ReportSwaggerOperationDocs.ReportControllerDescription)]
    public class ReportController(IReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Lists the reports the signed-in user may run.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the report menu and the filter form of the client.
        /// Request Flow: Client API GET -> ReportController.GetReports() -> IReportService.GetReportsAsync() -> report catalog.
        /// Validation Details: None; the request has no input.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.GetReportsAsync().
        /// Response Details: Standard ResultArgs holding a list of ReportCatalogResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>A consistent API response containing the reports.</returns>
        /// <response code="200">Successfully listed the reports.</response>
        /// <response code="401">The token is missing or invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Report.GetReports)]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.GetReportsSummary, Description = ReportSwaggerOperationDocs.GetReportsDescription)]
        public async Task<IActionResult> GetReports()
        {
            return ApiResultArgs(await service.GetReportsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Exports one report as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download, show or print a report.
        /// Request Flow: Client API POST -> ReportController.ExportReport() -> IReportService.ExportReportAsync() -> report definition -> Database -> renderer.
        /// Validation Details: ReportExportDTOValidator runs before the action (key, format, parameter names and value lengths).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IReportService.ExportReportAsync().
        /// Response Details: The file (PDF, XLSX, CSV or DOCX) with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">Report key, format, inline flag and parameter values.</param>
        /// <param name="cancellationToken">Signalled when the client goes away; the render is then cancelled.</param>
        /// <returns>The file, or the ResultArgs envelope of the refusal.</returns>
        /// <response code="200">The report file.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="401">The token is missing or invalid.</response>
        /// <response code="403">The token carries no diocese, parish or organisation for this report.</response>
        /// <response code="404">No report has this key.</response>
        /// <response code="422">The format, a parameter value or the size of the report is refused.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Report.ExportReport)]
        [SwaggerOperation(Summary = ReportSwaggerOperationDocs.ExportReportSummary, Description = ReportSwaggerOperationDocs.ExportReportDescription)]
        public async Task<IActionResult> ExportReport([FromBody] ReportExportDTO input, CancellationToken cancellationToken)
        {
            return ApiFileResultArgs(await service.ExportReportAsync(input, cancellationToken), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
