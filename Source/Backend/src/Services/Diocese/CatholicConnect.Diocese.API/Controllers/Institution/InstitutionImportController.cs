namespace CatholicConnect.Diocese.API.Controllers.Institution
{
    /// <summary>
    /// API controller for the Institutions import of the Diocese portal (menu Institutions, feature 73, decision IN28). The workbook is read in memory and never stored.
    /// Service Responsibility:
    /// - IInstitutionImportService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, never a value of the request.
    /// </summary>
    /// <param name="service">The service of the controller.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.InstitutionImport.ControllerDescription)]
    public class InstitutionImportController(IInstitutionImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Excel template of the Institutions import with the type and parish lists of the signed-in user's diocese and the instructions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: Client API GET -> InstitutionImportController.GetInstitutionTemplate() -> IInstitutionImportService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionImportService.GetImportTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 500.
        /// </remarks>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The template.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitutionTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.InstitutionImport.GetInstitutionTemplateSummary, Description = DioceseSwaggerOperationDocs.InstitutionImport.GetInstitutionTemplateDescription)]
        public async Task<IActionResult> GetInstitutionTemplate()
        {
            return ApiFileResultArgs(await service.GetImportTemplateAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded Institutions workbook and returns the errors and warnings of every row without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check step of the import.
        /// Request Flow: Client API POST -> InstitutionImportController.ValidateInstitutionImport() -> IInstitutionImportService.ValidateImportAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The check.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="422">The file is not a readable workbook with the template headings and rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ValidateInstitutionImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.InstitutionImport.ValidateInstitutionImportSummary, Description = DioceseSwaggerOperationDocs.InstitutionImport.ValidateInstitutionImportDescription)]
        public async Task<IActionResult> ValidateInstitutionImport([FromForm] InstitutionImportDTO input)
        {
            return ApiResultArgs(await service.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks the uploaded Institutions workbook again and saves every row without an error, each with the starter job roles of its type and its first administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step of the import.
        /// Request Flow: Client API POST -> InstitutionImportController.CommitInstitutionImport() -> IInstitutionImportService.CommitImportAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs with status 201, 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="422">No row can be saved, or the file is not readable.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.CommitInstitutionImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.InstitutionImport.CommitInstitutionImportSummary, Description = DioceseSwaggerOperationDocs.InstitutionImport.CommitInstitutionImportDescription)]
        public async Task<IActionResult> CommitInstitutionImport([FromForm] InstitutionImportDTO input)
        {
            return ApiResultArgs(await service.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
