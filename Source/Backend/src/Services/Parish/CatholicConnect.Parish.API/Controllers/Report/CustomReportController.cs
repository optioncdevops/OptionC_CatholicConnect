namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the custom reports of the Parish microservice (menu feature "Custom Reports", 70; decision P73): the column catalogue of a type, the
    /// saved reports of the parish, the preview of the builder, the viewer, the print and the Excel export. Every action needs a signed-in user with the right on
    /// the feature: Read Only may read, run, print and export, Read/Write may also save, update and delete. The parish is the token's (the legacy took it from the
    /// browser).
    /// Service Responsibility:
    /// - ICustomReportService returns ResultArgs; the column names of a run come from the catalogue in SQL only.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.CustomReports)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CustomReport.ControllerDescription)]
    public class CustomReportController(ICustomReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the catalogue columns of a report type.
        /// </summary>
        /// <remarks>
        /// Purpose: The column picker of the custom report builder.
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReportColumns() -> ICustomReportService.GetColumnsAsync() -> Database.
        /// Validation Details: The model binder refuses an unknown type; FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetColumnsAsync().
        /// Response Details: Standard ResultArgs holding the list of CustomReportColumnResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="reportType">The report type (1, 2, 3, 6 or 7).</param>
        /// <returns>The columns by category and order.</returns>
        /// <response code="200">The columns by category and order.</response>
        /// <response code="400">The report type is unknown.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCustomReportColumns)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.GetCustomReportColumnsSummary, Description = ParishSwaggerOperationDocs.CustomReport.GetCustomReportColumnsDescription)]
        public async Task<IActionResult> GetCustomReportColumns([FromQuery] CustomReportType reportType)
        {
            return ApiResultArgs(await service.GetColumnsAsync(reportType), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the custom reports of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Custom Reports list.
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReports() -> ICustomReportService.GetReportsAsync() -> Database.
        /// Validation Details: CustomReportListQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetReportsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CustomReportListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page and the total count.</response>
        /// <response code="400">The paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCustomReports)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.GetCustomReportsSummary, Description = ParishSwaggerOperationDocs.CustomReport.GetCustomReportsDescription)]
        public async Task<IActionResult> GetCustomReports([FromQuery] CustomReportListQueryDTO query)
        {
            return ApiResultArgs(await service.GetReportsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one custom report with its columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder of an existing report and title the viewer.
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReport() -> ICustomReportService.GetReportAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetReportAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The report.</returns>
        /// <response code="200">The report.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.GetCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.GetCustomReportDescription)]
        public async Task<IActionResult> GetCustomReport([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetReportAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of a report that is not saved yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The Refresh Data button of the builder.
        /// Request Flow: Client API GET -> CustomReportController.PreviewCustomReport() -> ICustomReportService.PreviewReportAsync() -> Database.
        /// Validation Details: CustomReportPreviewQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.PreviewReportAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportDataResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The type, the columns and the page.</param>
        /// <returns>The columns, the rows of the page and the total count.</returns>
        /// <response code="200">The columns, the rows of the page and the total count.</response>
        /// <response code="400">The type, the columns or the paging are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PreviewCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.PreviewCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.PreviewCustomReportDescription)]
        public async Task<IActionResult> PreviewCustomReport([FromQuery] CustomReportPreviewQueryDTO query)
        {
            return ApiResultArgs(await service.PreviewReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of a saved report.
        /// </summary>
        /// <remarks>
        /// Purpose: The custom report viewer.
        /// Request Flow: Client API GET -> CustomReportController.RunCustomReport() -> ICustomReportService.RunReportAsync() -> Database.
        /// Validation Details: CustomReportRunQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.RunReportAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportDataResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The report and the page.</param>
        /// <returns>The columns, the rows of the page and the total count.</returns>
        /// <response code="200">The columns, the rows of the page and the total count.</response>
        /// <response code="400">The paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.RunCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.RunCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.RunCustomReportDescription)]
        public async Task<IActionResult> RunCustomReport([FromQuery] CustomReportRunQueryDTO query)
        {
            return ApiResultArgs(await service.RunReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a saved report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of a custom report.
        /// Request Flow: Client API GET -> CustomReportController.PrintCustomReport() -> ICustomReportService.PrintReportAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.PrintReportAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportPrintResult with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish, or the parish is gone.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.PrintCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.PrintCustomReportDescription)]
        public async Task<IActionResult> PrintCustomReport([FromQuery] int id)
        {
            return ApiResultArgs(await service.PrintReportAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a saved report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the viewer.
        /// Request Flow: Client API GET -> CustomReportController.ExportCustomReport() -> ICustomReportService.ExportReportAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.ExportReportAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish, or the parish is gone.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.ExportCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.ExportCustomReportDescription)]
        public async Task<IActionResult> ExportCustomReport([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.ExportReportAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the builder of a new report.
        /// Request Flow: Client API POST -> CustomReportController.SaveCustomReport() -> ICustomReportService.SaveReportAsync() -> Database.
        /// Validation Details: CustomReportDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.SaveReportAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The new identifier.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name is used by another report of the parish.</response>
        /// <response code="422">A column is not of the report type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.SaveCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.SaveCustomReportDescription)]
        public async Task<IActionResult> SaveCustomReport([FromBody] CustomReportDTO input)
        {
            return ApiResultArgs(await service.SaveReportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the builder of an existing report.
        /// Request Flow: Client API PUT -> CustomReportController.UpdateCustomReport() -> ICustomReportService.UpdateReportAsync() -> Database.
        /// Validation Details: CustomReportUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.UpdateReportAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The outcome.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish.</response>
        /// <response code="409">The name is used by another report of the parish.</response>
        /// <response code="422">A column is not of the report type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.UpdateCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.UpdateCustomReportDescription)]
        public async Task<IActionResult> UpdateCustomReport([FromBody] CustomReportUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateReportAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CustomReportController.DeleteCustomReport() -> ICustomReportService.DeleteReportAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on feature 70.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.DeleteReportAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The outcome.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCustomReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CustomReport.DeleteCustomReportSummary, Description = ParishSwaggerOperationDocs.CustomReport.DeleteCustomReportDescription)]
        public async Task<IActionResult> DeleteCustomReport([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteReportAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
