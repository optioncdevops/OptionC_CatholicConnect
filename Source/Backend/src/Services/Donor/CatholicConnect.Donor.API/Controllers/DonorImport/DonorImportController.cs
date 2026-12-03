namespace CatholicConnect.Donor.API.Controllers.DonorImport
{
    /// <summary>
    /// API controller of the Import Donors wizard (legacy import-donors: template, upload, preview, save) and of Revert Last Import of the
    /// donor list. Admin only; the organisation and the user are always the token's and the role is re-checked on the server by
    /// DonorRoleAccessFilter. The workbook is read in memory and never stored.
    /// Service Responsibility:
    /// - IDonorImportService builds the template, checks the rows, imports and reverts, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.DonorImport.ControllerDescription)]
    public class DonorImportController(IDonorImportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the import template as a workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step.
        /// Request Flow: Client API GET -> DonorImportController.GetTemplate() -> IDonorImportService.GetTemplateAsync() -> Database (countries).
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorImportService.GetTemplateAsync().
        /// Response Details: DonorImport.xlsx with status 200, or the ResultArgs envelope with 401, 403, 500.
        /// </remarks>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetTemplate)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorImport.GetTemplateSummary, Description = DonorSwaggerOperationDocs.DonorImport.GetTemplateDescription)]
        public async Task<IActionResult> GetTemplate()
        {
            return ApiFileResultArgs(await service.GetTemplateAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the users of the last import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert Last Import dialog of the donor list.
        /// Request Flow: Client API GET -> DonorImportController.GetRevertList() -> IDonorImportService.GetRevertListAsync() -> Database.
        /// Validation Details: DonorImportQueryDTOValidator runs before the action (paging, search, sort).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorImportService.GetRevertListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of { userId, name, email } with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (first name, last name or e-mail prefix), sortBy (name, email), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetRevertList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorImport.GetRevertListSummary, Description = DonorSwaggerOperationDocs.DonorImport.GetRevertListDescription)]
        public async Task<IActionResult> GetRevertList([FromQuery] DonorImportQueryDTO query)
        {
            return ApiResultArgs(await service.GetRevertListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook and answers the checked rows; nothing is saved.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload and Preview steps.
        /// Request Flow: Client API POST (multipart) -> DonorImportController.Validate() -> IDonorImportService.ValidateAsync() -> Database (states, e-mails).
        /// Validation Details: DonorImportFileDTOValidator runs before the action (required, .xlsx, at most 2 MB); the service checks the content,
        /// the headers and every row.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorImportService.ValidateAsync().
        /// Response Details: Standard ResultArgs holding { rows, validCount, errorCount } with status 200, 400 (file or headers), 401, 403 or 500.
        /// </remarks>
        /// <param name="input">The multipart field file.</param>
        /// <returns>The checked rows.</returns>
        /// <response code="200">The checked rows (a file with row errors is still 200).</response>
        /// <response code="400">The file is missing, too large, not a workbook, has the wrong headers, no donor or more than 2,000.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Validate)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorImport.ValidateSummary, Description = DonorSwaggerOperationDocs.DonorImport.ValidateDescription)]
        public async Task<IActionResult> Validate([FromForm] DonorImportFileDTO input)
        {
            return ApiResultArgs(await service.ValidateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks the edited rows again and imports them.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save step.
        /// Request Flow: Client API POST -> DonorImportController.Commit() -> IDonorImportService.CommitAsync() -> Database.
        /// Validation Details: DonorImportCommitDTOValidator runs before the action (1 to 2,000 rows); the service checks every row again.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorImportService.CommitAsync().
        /// Response Details: Standard ResultArgs holding { createdCount, joinedCount, skippedCount } with status 200, or the rows with their
        /// errors with 422; 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The counts.</returns>
        /// <response code="200">Imported.</response>
        /// <response code="400">No row, or more than 2,000.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="422">Rows have errors; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Commit)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorImport.CommitSummary, Description = DonorSwaggerOperationDocs.DonorImport.CommitDescription)]
        public async Task<IActionResult> Commit([FromBody] DonorImportCommitDTO input)
        {
            return ApiResultArgs(await service.CommitAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Reverts the last import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert button of the Revert Last Import dialog (legacy revert-donor-details was a GET).
        /// Request Flow: Client API POST -> DonorImportController.Revert() -> IDonorImportService.RevertAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonorImportService.RevertAsync().
        /// Response Details: Standard ResultArgs holding { outcome, revertedCount } with status 200, 401, 403, 404 (nothing to revert) or 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Reverted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin of the organisation.</response>
        /// <response code="404">Nothing is left to revert.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Revert)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.DonorImport.RevertSummary, Description = DonorSwaggerOperationDocs.DonorImport.RevertDescription)]
        public async Task<IActionResult> Revert()
        {
            return ApiResultArgs(await service.RevertAsync(), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
