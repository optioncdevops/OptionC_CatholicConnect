namespace CatholicConnect.Parish.API.Controllers.StaffImport
{
    /// <summary>
    /// API controller for the staff Excel import of the Parish microservice (reached from the Staff screen, menu feature "Staff"): the template, the upload checked
    /// row by row, the review of the pending rows, the confirm and the discard. Every action needs a signed-in user with the right on the feature: Read Only may
    /// download the template and read the pending upload, Read/Write may also upload, confirm and discard.
    /// Service Responsibility:
    /// - IStaffImportService reads the upload in memory (never stored), stages it through the procedure that checks every row, saves the rows without an error on
    ///   confirm and returns ResultArgs; the parish and the uploader are the signed-in user's, never values of the request; a password never appears in any answer.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StaffImport.ControllerDescription)]
    public class StaffImportController(IStaffImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the staff import template with the drop-down lists of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: Client API GET -> StaffImportController.GetStaffTemplate() -> IStaffImportService.GetTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.GetTemplateAsync().
        /// Response Details: The workbook (application/vnd.openxmlformats-officedocument.spreadsheetml.sheet) with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffTemplate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.GetStaffTemplateSummary, Description = ParishSwaggerOperationDocs.StaffImport.GetStaffTemplateDescription)]
        public async Task<IActionResult> GetStaffTemplate()
        {
            return ApiFileResultArgs(await service.GetTemplateAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pending staff upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: Client API GET -> StaffImportController.GetStaffImport() -> IStaffImportService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a StaffImportSummaryResult, or null when nothing is pending, with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary, or null.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.GetStaffImportSummary, Description = ParishSwaggerOperationDocs.StaffImport.GetStaffImportDescription)]
        public async Task<IActionResult> GetStaffImport()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending staff rows with their errors.
        /// </summary>
        /// <remarks>
        /// Purpose: The grids of the import page (server-side paging and search, the filter on errors).
        /// Request Flow: Client API GET -> StaffImportController.GetStaffImportRows() -> IStaffImportService.GetRowsAsync() -> Database.
        /// Validation Details: ImportRowQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.GetRowsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffImportRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStaffImportRows)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.GetStaffImportRowsSummary, Description = ParishSwaggerOperationDocs.StaffImport.GetStaffImportRowsDescription)]
        public async Task<IActionResult> GetStaffImportRows([FromQuery] ImportRowQueryDTO query)
        {
            return ApiResultArgs(await service.GetRowsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded staff file and replaces the pending upload of the parish with its checked rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: Client API POST (multipart) -> StaffImportController.UploadStaffFile() -> IStaffImportService.UploadAsync() -> Database.
        /// Validation Details: ImportFileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.UploadAsync().
        /// Response Details: Standard ResultArgs holding the StaffImportSummaryResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The filled template.</param>
        /// <returns>The summary of the new pending upload.</returns>
        /// <response code="200">Uploaded and checked.</response>
        /// <response code="400">No file, too large, or not an .xlsx workbook.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="422">The file is not the template, has no row or too many rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadStaffFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.UploadStaffFileSummary, Description = ParishSwaggerOperationDocs.StaffImport.UploadStaffFileDescription)]
        public async Task<IActionResult> UploadStaffFile([FromForm] ImportFileDTO input)
        {
            return ApiResultArgs(await service.UploadAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the staff rows without an error of the pending upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: Client API POST -> StaffImportController.ConfirmStaffImport() -> IStaffImportService.ConfirmAsync() -> Database.
        /// Validation Details: ImportConfirmDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.ConfirmAsync().
        /// Response Details: Standard ResultArgs holding the StaffImportCommitResult with status 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The pending upload the user reviewed.</param>
        /// <returns>The counts.</returns>
        /// <response code="200">Imported.</response>
        /// <response code="400">The upload identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The upload was replaced or removed.</response>
        /// <response code="422">Every row has an error.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ConfirmStaffImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.ConfirmStaffImportSummary, Description = ParishSwaggerOperationDocs.StaffImport.ConfirmStaffImportDescription)]
        public async Task<IActionResult> ConfirmStaffImport([FromBody] ImportConfirmDTO input)
        {
            return ApiResultArgs(await service.ConfirmAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending staff upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: Client API DELETE -> StaffImportController.DiscardStaffImport() -> IStaffImportService.DiscardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.DiscardAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Nothing is pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DiscardStaffImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffImport.DiscardStaffImportSummary, Description = ParishSwaggerOperationDocs.StaffImport.DiscardStaffImportDescription)]
        public async Task<IActionResult> DiscardStaffImport()
        {
            return ApiResultArgs(await service.DiscardAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
