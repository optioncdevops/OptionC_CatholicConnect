namespace CatholicConnect.Institution.API.Controllers.StaffImport
{
    /// <summary>
    /// API controller of Import Staff of the Institution portal (the Import Staff button of the Staff list; decision IN28; Institutions phase IN3 item IN3-5). Every action
    /// needs an Institution token for an institution and the Staff right (the check and the confirm are POST and need Manage). No file is kept on the server.
    /// Service Responsibility:
    /// - IStaffImportService builds the template, checks a workbook and saves its valid rows, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.StaffImport.ControllerDescription)]
    public class StaffImportController(IStaffImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Import Staff Excel template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step.
        /// Request Flow: Client API GET -> StaffImportController.GetStaffTemplate() -> IStaffImportService.GetImportTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.GetImportTemplateAsync().
        /// Response Details: The .xlsx file, or a ResultArgs with 401, 403, 500.
        /// </remarks>
        /// <returns>The template.</returns>
        /// <response code="200">The template.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffTemplate)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffImport.GetStaffTemplateSummary, Description = InstitutionSwaggerOperationDocs.StaffImport.GetStaffTemplateDescription)]
        public async Task<IActionResult> GetStaffTemplate()
        {
            return ApiFileResultArgs(await service.GetImportTemplateAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook and returns the errors of every row without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check step.
        /// Request Flow: Client API POST -> StaffImportController.ValidateStaffImport() -> IStaffImportService.ValidateImportAsync() -> Database.
        /// Validation Details: StaffImportDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs holding a StaffImportValidationResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The check.</returns>
        /// <response code="200">The check (rows may have errors).</response>
        /// <response code="400">No file, an empty or too large file, or not an .xlsx.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="422">The file cannot be read, has wrong headings or too many rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.ValidateStaffImport)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffImport.ValidateStaffImportSummary, Description = InstitutionSwaggerOperationDocs.StaffImport.ValidateStaffImportDescription)]
        public async Task<IActionResult> ValidateStaffImport([FromForm] StaffImportDTO input)
        {
            return ApiResultArgs(await service.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks the workbook again, saves every row without an error and invites the Can Sign In rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm step.
        /// Request Flow: Client API POST -> StaffImportController.CommitStaffImport() -> IStaffImportService.CommitImportAsync() -> Database and the invitation mails.
        /// Validation Details: StaffImportDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs holding a StaffImportCommitResult with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">No file, an empty or too large file, or not an .xlsx.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="422">No row can be saved, or the file is not readable.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.CommitStaffImport)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffImport.CommitStaffImportSummary, Description = InstitutionSwaggerOperationDocs.StaffImport.CommitStaffImportDescription)]
        public async Task<IActionResult> CommitStaffImport([FromForm] StaffImportDTO input)
        {
            return ApiResultArgs(await service.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
