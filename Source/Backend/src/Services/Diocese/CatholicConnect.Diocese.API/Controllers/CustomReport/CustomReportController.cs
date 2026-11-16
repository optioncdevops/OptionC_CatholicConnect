namespace CatholicConnect.Diocese.API.Controllers.CustomReport
{
    /// <summary>
    /// API controller for the custom reports of the signed-in user's diocese in the Diocese microservice (menu feature "Custom Report"): the report types Pastor, Staff, Religious Men and
    /// Religious Women, built from a server-owned column catalogue.
    /// Service Responsibility:
    /// - ICustomReportService applies the business rules and returns ResultArgs; every action is limited to the user's diocese and a column is only ever a catalogue column of the report type.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.CustomReport)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CustomReport.ControllerDescription)]
    public class CustomReportController(ICustomReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the custom reports of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The custom report list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReports() -> ICustomReportService.GetCustomReportListAsync() -> Database.
        /// Validation Details: CustomReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetCustomReportListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CustomReportSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCustomReports)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportsSummary, Description = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportsDescription)]
        public async Task<IActionResult> GetCustomReports([FromQuery] CustomReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetCustomReportListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one custom report of the diocese with its column ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder when a report is edited or viewed.
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReport() -> ICustomReportService.GetCustomReportByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetCustomReportByIdAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The report.</returns>
        /// <response code="200">The report.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such report in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCustomReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportSummary, Description = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportDescription)]
        public async Task<IActionResult> GetCustomReport([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCustomReportByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the column catalogue of a report type, grouped by category.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the column picker of the builder.
        /// Request Flow: Client API GET -> CustomReportController.GetCustomReportColumns() -> ICustomReportService.GetCustomReportColumnsAsync() -> Database.
        /// Validation Details: CustomReportColumnsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.GetCustomReportColumnsAsync().
        /// Response Details: Standard ResultArgs holding the column groups with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The report type.</param>
        /// <returns>The column groups.</returns>
        /// <response code="200">The column groups.</response>
        /// <response code="400">The report type is not valid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCustomReportColumns)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportColumnsSummary, Description = DioceseSwaggerOperationDocs.CustomReport.GetCustomReportColumnsDescription)]
        public async Task<IActionResult> GetCustomReportColumns([FromQuery] CustomReportColumnsQueryDTO query)
        {
            return ApiResultArgs(await service.GetCustomReportColumnsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Runs a custom report, a saved one or the builder preview, and returns one page of it.
        /// </summary>
        /// <remarks>
        /// Purpose: The report viewer and the builder preview.
        /// Request Flow: Client API GET -> CustomReportController.RunCustomReport() -> ICustomReportService.RunCustomReportAsync() -> Database.
        /// Validation Details: CustomReportRunQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.RunCustomReportAsync().
        /// Response Details: Standard ResultArgs holding a CustomReportRunResult (the headers and the rows as arrays) with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the saved report or the type with its columns.</param>
        /// <returns>The columns and the rows of the page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such saved report in the diocese.</response>
        /// <response code="422">A column is not an active column of the report type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.RunCustomReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.RunCustomReportSummary, Description = DioceseSwaggerOperationDocs.CustomReport.RunCustomReportDescription)]
        public async Task<IActionResult> RunCustomReport([FromQuery] CustomReportRunQueryDTO query)
        {
            return ApiResultArgs(await service.RunCustomReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom report to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of a new report.
        /// Request Flow: Client API POST -> CustomReportController.SaveCustomReport() -> ICustomReportService.AddCustomReportAsync() -> Database.
        /// Validation Details: CustomReportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.AddCustomReportAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new report.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A report of the type with the same name exists.</response>
        /// <response code="422">A column is not an active column of the report type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCustomReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.SaveCustomReportSummary, Description = DioceseSwaggerOperationDocs.CustomReport.SaveCustomReportDescription)]
        public async Task<IActionResult> SaveCustomReport([FromBody] CustomReportDTO input)
        {
            return ApiResultArgs(await service.AddCustomReportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of an existing report.
        /// Request Flow: Client API PUT -> CustomReportController.UpdateCustomReport() -> ICustomReportService.UpdateCustomReportAsync() -> Database.
        /// Validation Details: CustomReportUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.UpdateCustomReportAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such report in the diocese.</response>
        /// <response code="409">A report of the type with the same name exists.</response>
        /// <response code="422">A column is not an active column of the report type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCustomReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.UpdateCustomReportSummary, Description = DioceseSwaggerOperationDocs.CustomReport.UpdateCustomReportDescription)]
        public async Task<IActionResult> UpdateCustomReport([FromBody] CustomReportUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateCustomReportAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CustomReportController.DeleteCustomReport() -> ICustomReportService.DeleteCustomReportAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICustomReportService.DeleteCustomReportAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such report in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCustomReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CustomReport.DeleteCustomReportSummary, Description = DioceseSwaggerOperationDocs.CustomReport.DeleteCustomReportDescription)]
        public async Task<IActionResult> DeleteCustomReport([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCustomReportAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
