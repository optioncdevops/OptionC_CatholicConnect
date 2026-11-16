namespace CatholicConnect.Diocese.API.Controllers.ParishImport
{
    /// <summary>
    /// API controller for the Import Parish page of the Diocese microservice (menu feature "Parish"): the Excel template, the validation of an uploaded workbook and its commit. The
    /// template is open to Read Only; validating and saving need Read/Write. The workbook (which holds the passwords of the parish administrators) is read in memory and never stored.
    /// Service Responsibility:
    /// - IParishImportService applies the business rules and returns ResultArgs; the diocese and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Parish)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.ParishImport.ControllerDescription)]
    public class ParishImportController(IParishImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Downloads the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: Client API GET -> ParishImportController.GetParishTemplate() -> IParishImportService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishImportService.GetImportTemplateAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The template workbook.</returns>
        /// <response code="200">The template.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishImport.GetParishTemplateSummary, Description = DioceseSwaggerOperationDocs.ParishImport.GetParishTemplateDescription)]
        public async Task<IActionResult> GetParishTemplate()
        {
            return ApiFileResultArgs(await service.GetImportTemplateAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Validates an uploaded workbook without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: Client API POST (multipart) -> ParishImportController.ValidateParishImport() -> IParishImportService.ValidateImportAsync() -> Database.
        /// Validation Details: ParishImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs holding a ParishImportValidationResult with status 200 (also when rows have errors), or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The validation of every row.</returns>
        /// <response code="200">The validation.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">The file is not a readable workbook with the template headings and rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ValidateParishImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishImport.ValidateParishImportSummary, Description = DioceseSwaggerOperationDocs.ParishImport.ValidateParishImportDescription)]
        public async Task<IActionResult> ValidateParishImport([FromForm] ParishImportDTO input)
        {
            return ApiResultArgs(await service.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves every row of an uploaded workbook as a parish with its administrator account, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: Client API POST (multipart) -> ParishImportController.CommitParishImport() -> IParishImportService.CommitImportAsync() -> Database.
        /// Validation Details: ParishImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs holding the number of rows saved with status 201, or 400, 401, 403, 409, 422 (the file has errors), 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The number of parishes saved.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another user added data while importing.</response>
        /// <response code="422">The file is unreadable or has errors; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.CommitParishImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishImport.CommitParishImportSummary, Description = DioceseSwaggerOperationDocs.ParishImport.CommitParishImportDescription)]
        public async Task<IActionResult> CommitParishImport([FromForm] ParishImportDTO input)
        {
            return ApiResultArgs(await service.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
