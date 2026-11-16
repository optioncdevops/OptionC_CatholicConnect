namespace CatholicConnect.Diocese.API.Controllers.VicariateImport
{
    /// <summary>
    /// API controller for the Import Vicariate page of the Diocese microservice (menu feature "Vicariate"): the Excel template, the validation of an uploaded workbook and its
    /// commit. The template is open to Read Only; validating and saving need Read/Write. The workbook is read in memory and never stored.
    /// Service Responsibility:
    /// - IVicariateImportService applies the business rules and returns ResultArgs; the diocese and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Vicariate)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.VicariateImport.ControllerDescription)]
    public class VicariateImportController(IVicariateImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Downloads the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: Client API GET -> VicariateImportController.GetVicariateTemplate() -> IVicariateImportService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateImportService.GetImportTemplateAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The template workbook.</returns>
        /// <response code="200">The template.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetVicariateTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.VicariateImport.GetVicariateTemplateSummary, Description = DioceseSwaggerOperationDocs.VicariateImport.GetVicariateTemplateDescription)]
        public async Task<IActionResult> GetVicariateTemplate()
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
        /// Request Flow: Client API POST (multipart) -> VicariateImportController.ValidateVicariateImport() -> IVicariateImportService.ValidateImportAsync() -> Database.
        /// Validation Details: VicariateImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs holding a VicariateImportValidationResult with status 200 (also when rows have errors), or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The validation of every row.</returns>
        /// <response code="200">The validation.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">The file is not a readable workbook with the template headings and rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ValidateVicariateImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.VicariateImport.ValidateVicariateImportSummary, Description = DioceseSwaggerOperationDocs.VicariateImport.ValidateVicariateImportDescription)]
        public async Task<IActionResult> ValidateVicariateImport([FromForm] VicariateImportDTO input)
        {
            return ApiResultArgs(await service.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves every row of an uploaded workbook as a vicariate, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: Client API POST (multipart) -> VicariateImportController.CommitVicariateImport() -> IVicariateImportService.CommitImportAsync() -> Database.
        /// Validation Details: VicariateImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IVicariateImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs holding the number of rows saved with status 201, or 400, 401, 403, 409, 422 (the file has errors), 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The number of vicariates saved.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another user added data while importing.</response>
        /// <response code="422">The file is unreadable or has errors; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.CommitVicariateImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.VicariateImport.CommitVicariateImportSummary, Description = DioceseSwaggerOperationDocs.VicariateImport.CommitVicariateImportDescription)]
        public async Task<IActionResult> CommitVicariateImport([FromForm] VicariateImportDTO input)
        {
            return ApiResultArgs(await service.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
