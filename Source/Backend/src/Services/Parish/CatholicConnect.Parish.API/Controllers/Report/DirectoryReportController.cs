namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the member directory of the Parish microservice (menu "Member Directories", feature 76): the six directory types and the family
    /// drill-down. Every action needs a signed-in user with a right on the feature (reading is the only action); the parish is the token's.
    /// Service Responsibility:
    /// - IDirectoryReportService returns ResultArgs; Print answers the rows with the letterhead and Export answers an .xlsx file (decision P74).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MemberDirectory)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.DirectoryReport.ControllerDescription)]
    public class DirectoryReportController(IDirectoryReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a directory type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Directory grid.
        /// Request Flow: Client API GET -> DirectoryReportController.GetDirectory() -> IDirectoryReportService.GetDirectoryAsync() -> Database.
        /// Validation Details: DirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDirectoryReportService.GetDirectoryAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The type, the paging, the search and the sort.</param>
        /// <returns>One page of rows.</returns>
        /// <response code="200">One page of rows.</response>
        /// <response code="400">The type or the paging is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDirectory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DirectoryReport.GetDirectorySummary, Description = ParishSwaggerOperationDocs.DirectoryReport.GetDirectoryDescription)]
        public async Task<IActionResult> GetDirectory([FromQuery] DirectoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetDirectoryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a directory type ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Directory.
        /// Request Flow: Client API GET -> DirectoryReportController.PrintDirectory() -> IDirectoryReportService.PrintDirectoryAsync() -> Database.
        /// Validation Details: DirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDirectoryReportService.PrintDirectoryAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>The rows with the letterhead.</returns>
        /// <response code="200">The rows with the letterhead.</response>
        /// <response code="422">More rows than one print holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintDirectory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DirectoryReport.PrintDirectorySummary, Description = ParishSwaggerOperationDocs.DirectoryReport.PrintDirectoryDescription)]
        public async Task<IActionResult> PrintDirectory([FromQuery] DirectoryQueryDTO query)
        {
            return ApiResultArgs(await service.PrintDirectoryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a directory type as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Directory.
        /// Request Flow: Client API GET -> DirectoryReportController.ExportDirectory() -> IDirectoryReportService.ExportDirectoryAsync() -> Database.
        /// Validation Details: DirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDirectoryReportService.ExportDirectoryAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="422">More rows than one export holds.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportDirectory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DirectoryReport.ExportDirectorySummary, Description = ParishSwaggerOperationDocs.DirectoryReport.ExportDirectoryDescription)]
        public async Task<IActionResult> ExportDirectory([FromQuery] DirectoryQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportDirectoryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a family of the parish with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The family drill-down of the Member Directory.
        /// Request Flow: Client API GET -> DirectoryReportController.GetDirectoryFamily() -> IDirectoryReportService.GetFamilyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDirectoryReportService.GetFamilyAsync().
        /// Response Details: Standard ResultArgs holding the family with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>The family with its members.</returns>
        /// <response code="200">The family with its members.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDirectoryFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DirectoryReport.GetDirectoryFamilySummary, Description = ParishSwaggerOperationDocs.DirectoryReport.GetDirectoryFamilyDescription)]
        public async Task<IActionResult> GetDirectoryFamily([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetFamilyAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
