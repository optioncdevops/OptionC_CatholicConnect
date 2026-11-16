namespace CatholicConnect.Diocese.API.Controllers.StaffImport
{
    /// <summary>
    /// API controller for the Import Staff page of the Diocese microservice (menu feature "Staff Details"): the Excel template, the validation of an uploaded workbook and its commit. The template is
    /// open to Read Only; validating and saving need Read/Write. The workbook is read in memory and never stored; it carries no password (the commit carries one default password for the accounts).
    /// Service Responsibility:
    /// - IStaffImportService applies the business rules and returns ResultArgs; the diocese and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.StaffImport.ControllerDescription)]
    public class StaffImportController(IStaffImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Downloads the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: Client API GET -> StaffImportController.GetStaffTemplate() -> IStaffImportService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.GetImportTemplateAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The template workbook.</returns>
        /// <response code="200">The template.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetStaffTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.StaffImport.GetStaffTemplateSummary, Description = DioceseSwaggerOperationDocs.StaffImport.GetStaffTemplateDescription)]
        public async Task<IActionResult> GetStaffTemplate()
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
        /// Request Flow: Client API POST (multipart) -> StaffImportController.ValidateStaffImport() -> IStaffImportService.ValidateImportAsync() -> Database.
        /// Validation Details: StaffImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs holding a StaffImportValidationResult with status 200 (also when rows have errors), or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The validation of every row.</returns>
        /// <response code="200">The validation.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">The file is not a readable workbook with the template headings and rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ValidateStaffImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.StaffImport.ValidateStaffImportSummary, Description = DioceseSwaggerOperationDocs.StaffImport.ValidateStaffImportDescription)]
        public async Task<IActionResult> ValidateStaffImport([FromForm] StaffImportDTO input)
        {
            return ApiResultArgs(await service.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves every row of an uploaded workbook as a staff member with a sign-in account, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: Client API POST (multipart) -> StaffImportController.CommitStaffImport() -> IStaffImportService.CommitImportAsync() -> Database.
        /// Validation Details: StaffImportCommitDTOValidator runs before the action (the file rules and the default password rules); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs holding the number of rows saved with status 201, or 400, 401, 403, 409, 422 (the file has errors), 500. The password is never part of an answer.
        /// </remarks>
        /// <param name="input">The workbook and the default password.</param>
        /// <returns>The number of staff members saved.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">No file, empty, too large or not an .xlsx name, or a default password that breaks the password rules.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another user added data while importing.</response>
        /// <response code="422">The file is unreadable or has errors; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.CommitStaffImport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.StaffImport.CommitStaffImportSummary, Description = DioceseSwaggerOperationDocs.StaffImport.CommitStaffImportDescription)]
        public async Task<IActionResult> CommitStaffImport([FromForm] StaffImportCommitDTO input)
        {
            return ApiResultArgs(await service.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
