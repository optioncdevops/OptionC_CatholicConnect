namespace CatholicConnect.Parish.API.Controllers.FamilyImport
{
    /// <summary>
    /// API controller for the families and members Excel import of the Parish microservice (reached from the Families screen, menu feature "Families"): the
    /// template, the upload checked row by row, the review of the pending rows, the confirm and the discard. Every action needs a signed-in user with the right on
    /// the feature: Read Only may download the template and read the pending upload, Read/Write may also upload, confirm and discard.
    /// Service Responsibility:
    /// - IFamilyImportService reads the upload in memory (never stored), stages it through the procedure that checks every row (a family is imported whole or not
    ///   at all), saves the families without an error on confirm and returns ResultArgs; the parish and the uploader are the signed-in user's; a password never
    ///   appears in any answer.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyImport.ControllerDescription)]
    public class FamilyImportController(IFamilyImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the families and members import template with the drop-down lists of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: Client API GET -> FamilyImportController.GetFamilyTemplate() -> IFamilyImportService.GetTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.GetTemplateAsync().
        /// Response Details: The workbook (application/vnd.openxmlformats-officedocument.spreadsheetml.sheet) with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyTemplate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.GetFamilyTemplateSummary, Description = ParishSwaggerOperationDocs.FamilyImport.GetFamilyTemplateDescription)]
        public async Task<IActionResult> GetFamilyTemplate()
        {
            return ApiFileResultArgs(await service.GetTemplateAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pending families and members upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: Client API GET -> FamilyImportController.GetFamilyImport() -> IFamilyImportService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a FamilyImportSummaryResult, or null when nothing is pending, with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary, or null.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.GetFamilyImportSummary, Description = ParishSwaggerOperationDocs.FamilyImport.GetFamilyImportDescription)]
        public async Task<IActionResult> GetFamilyImport()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending family rows with their errors.
        /// </summary>
        /// <remarks>
        /// Purpose: The Families grids of the import page (server-side paging and search, the filter on errors).
        /// Request Flow: Client API GET -> FamilyImportController.GetFamilyImportRows() -> IFamilyImportService.GetFamilyRowsAsync() -> Database.
        /// Validation Details: ImportRowQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.GetFamilyRowsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyImportFamilyRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyImportRows)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.GetFamilyImportRowsSummary, Description = ParishSwaggerOperationDocs.FamilyImport.GetFamilyImportRowsDescription)]
        public async Task<IActionResult> GetFamilyImportRows([FromQuery] ImportRowQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyRowsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending member rows with their errors.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members grids of the import page (server-side paging and search, the filter on errors).
        /// Request Flow: Client API GET -> FamilyImportController.GetMemberImportRows() -> IFamilyImportService.GetMemberRowsAsync() -> Database.
        /// Validation Details: ImportRowQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.GetMemberRowsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyImportMemberRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMemberImportRows)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.GetMemberImportRowsSummary, Description = ParishSwaggerOperationDocs.FamilyImport.GetMemberImportRowsDescription)]
        public async Task<IActionResult> GetMemberImportRows([FromQuery] ImportRowQueryDTO query)
        {
            return ApiResultArgs(await service.GetMemberRowsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded families and members file and replaces the pending upload of the parish with its checked rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: Client API POST (multipart) -> FamilyImportController.UploadFamilyFile() -> IFamilyImportService.UploadAsync() -> Database.
        /// Validation Details: ImportFileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.UploadAsync().
        /// Response Details: Standard ResultArgs holding the FamilyImportSummaryResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The filled template.</param>
        /// <returns>The summary of the new pending upload.</returns>
        /// <response code="200">Uploaded and checked.</response>
        /// <response code="400">No file, too large, or not an .xlsx workbook.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="422">The file is not the template, has no family or too many rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadFamilyFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.UploadFamilyFileSummary, Description = ParishSwaggerOperationDocs.FamilyImport.UploadFamilyFileDescription)]
        public async Task<IActionResult> UploadFamilyFile([FromForm] ImportFileDTO input)
        {
            return ApiResultArgs(await service.UploadAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the families without an error of the pending upload with their members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: Client API POST -> FamilyImportController.ConfirmFamilyImport() -> IFamilyImportService.ConfirmAsync() -> Database.
        /// Validation Details: ImportConfirmDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.ConfirmAsync().
        /// Response Details: Standard ResultArgs holding the FamilyImportCommitResult with status 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The pending upload the user reviewed.</param>
        /// <returns>The counts.</returns>
        /// <response code="200">Imported.</response>
        /// <response code="400">The upload identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The upload was replaced or removed.</response>
        /// <response code="422">Every family has an error.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ConfirmFamilyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.ConfirmFamilyImportSummary, Description = ParishSwaggerOperationDocs.FamilyImport.ConfirmFamilyImportDescription)]
        public async Task<IActionResult> ConfirmFamilyImport([FromBody] ImportConfirmDTO input)
        {
            return ApiResultArgs(await service.ConfirmAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending families and members upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: Client API DELETE -> FamilyImportController.DiscardFamilyImport() -> IFamilyImportService.DiscardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyImportService.DiscardAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Nothing is pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DiscardFamilyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyImport.DiscardFamilyImportSummary, Description = ParishSwaggerOperationDocs.FamilyImport.DiscardFamilyImportDescription)]
        public async Task<IActionResult> DiscardFamilyImport()
        {
            return ApiResultArgs(await service.DiscardAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
