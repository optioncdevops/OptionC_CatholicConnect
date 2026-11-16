namespace CatholicConnect.Parish.API.Controllers.EucharistImport
{
    /// <summary>
    /// API controller for the holy eucharist Excel import of the Parish microservice (reached from the Eucharist register screen, menu feature "Eucharist", 10): the
    /// template, the upload checked row by row, the review of the pending rows, the confirm and the discard. Every action needs a signed-in user with the right on the feature: Read Only may
    /// download the template and read the pending upload, Read/Write may also upload, confirm and discard.
    /// Service Responsibility:
    /// - ISacramentImportService (the shared service of the four register imports, called with SacramentImportKind.Eucharist) reads the upload in memory (never
    ///   stored), stages it through the procedure that checks every row with the rules of the register form, saves the rows without an error on confirm and returns
    ///   ResultArgs; the parish and the uploader are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Eucharist)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.EucharistImport.ControllerDescription)]
    public class EucharistImportController(ISacramentImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the holy eucharist import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: Client API GET -> EucharistImportController.GetEucharistTemplate() -> ISacramentImportService.GetTemplateAsync().
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.GetTemplateAsync().
        /// Response Details: The workbook (application/vnd.openxmlformats-officedocument.spreadsheetml.sheet) with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharistTemplate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.GetEucharistTemplateSummary, Description = ParishSwaggerOperationDocs.EucharistImport.GetEucharistTemplateDescription)]
        public async Task<IActionResult> GetEucharistTemplate()
        {
            return ApiFileResultArgs(await service.GetTemplateAsync(SacramentImportKind.Eucharist), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pending holy eucharist upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: Client API GET -> EucharistImportController.GetEucharistImport() -> ISacramentImportService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a SacramentImportSummaryResult, or null when nothing is pending, with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary, or null.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharistImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.GetEucharistImportSummary, Description = ParishSwaggerOperationDocs.EucharistImport.GetEucharistImportDescription)]
        public async Task<IActionResult> GetEucharistImport()
        {
            return ApiResultArgs(await service.GetSummaryAsync(SacramentImportKind.Eucharist), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending holy eucharist rows with their errors.
        /// </summary>
        /// <remarks>
        /// Purpose: The grids of the import page (server-side paging and search, the filter on errors).
        /// Request Flow: Client API GET -> EucharistImportController.GetEucharistImportRows() -> ISacramentImportService.GetRowsAsync() -> Database.
        /// Validation Details: ImportRowQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.GetRowsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SacramentImportRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and error filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetEucharistImportRows)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.GetEucharistImportRowsSummary, Description = ParishSwaggerOperationDocs.EucharistImport.GetEucharistImportRowsDescription)]
        public async Task<IActionResult> GetEucharistImportRows([FromQuery] ImportRowQueryDTO query)
        {
            return ApiResultArgs(await service.GetRowsAsync(SacramentImportKind.Eucharist, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded holy eucharist file and replaces the pending upload of the parish with its checked rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: Client API POST (multipart) -> EucharistImportController.UploadEucharistFile() -> ISacramentImportService.UploadAsync() -> Database.
        /// Validation Details: ImportFileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.UploadAsync().
        /// Response Details: Standard ResultArgs holding the SacramentImportSummaryResult with status 200, or 400, 401, 403, 404, 422, 500.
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
        [ActionName(ApiActionName.Parish.UploadEucharistFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.UploadEucharistFileSummary, Description = ParishSwaggerOperationDocs.EucharistImport.UploadEucharistFileDescription)]
        public async Task<IActionResult> UploadEucharistFile([FromForm] ImportFileDTO input)
        {
            return ApiResultArgs(await service.UploadAsync(SacramentImportKind.Eucharist, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the holy eucharist rows without an error of the pending upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: Client API POST -> EucharistImportController.ConfirmEucharistImport() -> ISacramentImportService.ConfirmAsync() -> Database.
        /// Validation Details: ImportConfirmDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.ConfirmAsync().
        /// Response Details: Standard ResultArgs holding the SacramentImportCommitResult with status 200, or 400, 401, 403, 409, 422, 500.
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
        [ActionName(ApiActionName.Parish.ConfirmEucharistImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.ConfirmEucharistImportSummary, Description = ParishSwaggerOperationDocs.EucharistImport.ConfirmEucharistImportDescription)]
        public async Task<IActionResult> ConfirmEucharistImport([FromBody] ImportConfirmDTO input)
        {
            return ApiResultArgs(await service.ConfirmAsync(SacramentImportKind.Eucharist, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending holy eucharist upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: Client API DELETE -> EucharistImportController.DiscardEucharistImport() -> ISacramentImportService.DiscardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentImportService.DiscardAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Nothing is pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DiscardEucharistImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.EucharistImport.DiscardEucharistImportSummary, Description = ParishSwaggerOperationDocs.EucharistImport.DiscardEucharistImportDescription)]
        public async Task<IActionResult> DiscardEucharistImport()
        {
            return ApiResultArgs(await service.DiscardAsync(SacramentImportKind.Eucharist), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
