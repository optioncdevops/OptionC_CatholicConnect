namespace CatholicConnect.Parish.API.Controllers.MatrimonyImport
{
    /// <summary>
    /// API controller for the matrimony Excel import of the Parish microservice (reached from the Matrimony register screen, menu feature "Matrimony", 12): the
    /// template, the upload checked row by row, the review of the pending rows, the confirm and the discard. Every action needs a signed-in user with the right on the feature: Read Only may
    /// download the template and read the pending upload, Read/Write may also upload, confirm and discard.
    /// Service Responsibility:
    /// - ISacramentImportService (the shared service of the four register imports, called with SacramentImportKind.Matrimony) reads the upload in memory (never
    ///   stored), stages it through the procedure that checks every row with the rules of the register form, saves the rows without an error on confirm and returns
    ///   ResultArgs; the parish and the uploader are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Matrimony)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MatrimonyImport.ControllerDescription)]
    public class MatrimonyImportController(ISacramentImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the matrimony import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template button of the import page.
        /// Request Flow: Client API GET -> MatrimonyImportController.GetMatrimonyTemplate() -> ISacramentImportService.GetTemplateAsync().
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
        [ActionName(ApiActionName.Parish.GetMatrimonyTemplate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyTemplateSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyTemplateDescription)]
        public async Task<IActionResult> GetMatrimonyTemplate()
        {
            return ApiFileResultArgs(await service.GetTemplateAsync(SacramentImportKind.Matrimony), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pending matrimony upload of the parish with its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary of the import page.
        /// Request Flow: Client API GET -> MatrimonyImportController.GetMatrimonyImport() -> ISacramentImportService.GetSummaryAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetMatrimonyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyImportSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyImportDescription)]
        public async Task<IActionResult> GetMatrimonyImport()
        {
            return ApiResultArgs(await service.GetSummaryAsync(SacramentImportKind.Matrimony), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending matrimony rows with their errors.
        /// </summary>
        /// <remarks>
        /// Purpose: The grids of the import page (server-side paging and search, the filter on errors).
        /// Request Flow: Client API GET -> MatrimonyImportController.GetMatrimonyImportRows() -> ISacramentImportService.GetRowsAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetMatrimonyImportRows)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyImportRowsSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.GetMatrimonyImportRowsDescription)]
        public async Task<IActionResult> GetMatrimonyImportRows([FromQuery] ImportRowQueryDTO query)
        {
            return ApiResultArgs(await service.GetRowsAsync(SacramentImportKind.Matrimony, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded matrimony file and replaces the pending upload of the parish with its checked rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the import page.
        /// Request Flow: Client API POST (multipart) -> MatrimonyImportController.UploadMatrimonyFile() -> ISacramentImportService.UploadAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.UploadMatrimonyFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.UploadMatrimonyFileSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.UploadMatrimonyFileDescription)]
        public async Task<IActionResult> UploadMatrimonyFile([FromForm] ImportFileDTO input)
        {
            return ApiResultArgs(await service.UploadAsync(SacramentImportKind.Matrimony, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the matrimony rows without an error of the pending upload.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm button of the import page.
        /// Request Flow: Client API POST -> MatrimonyImportController.ConfirmMatrimonyImport() -> ISacramentImportService.ConfirmAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.ConfirmMatrimonyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.ConfirmMatrimonyImportSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.ConfirmMatrimonyImportDescription)]
        public async Task<IActionResult> ConfirmMatrimonyImport([FromBody] ImportConfirmDTO input)
        {
            return ApiResultArgs(await service.ConfirmAsync(SacramentImportKind.Matrimony, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the pending matrimony upload of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard button of the import page.
        /// Request Flow: Client API DELETE -> MatrimonyImportController.DiscardMatrimonyImport() -> ISacramentImportService.DiscardAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.DiscardMatrimonyImport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MatrimonyImport.DiscardMatrimonyImportSummary, Description = ParishSwaggerOperationDocs.MatrimonyImport.DiscardMatrimonyImportDescription)]
        public async Task<IActionResult> DiscardMatrimonyImport()
        {
            return ApiResultArgs(await service.DiscardAsync(SacramentImportKind.Matrimony), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
