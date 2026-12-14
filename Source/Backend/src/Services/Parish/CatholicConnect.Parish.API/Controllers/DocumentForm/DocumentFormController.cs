namespace CatholicConnect.Parish.API.Controllers.DocumentForm
{
    /// <summary>
    /// API controller for the Online Forms of the Document Library of the Parish microservice (feature 320, phase DC3): the fields of a document with the
    /// access mode Online Form, its submissions, one submission with its answers, the review and the Excel export. Every action needs a signed-in user with
    /// the right on the feature: Read Only may read, Read/Write may also change; the service also lets only the Parish Admin and the Pastor use it (403 for
    /// any other role: the submissions name parishioners).
    /// Service Responsibility:
    /// - IDocumentFormService applies the business rules and returns ResultArgs; the parish, the user and the role are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.DocumentLibrary)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.DocumentForm.ControllerDescription)]
    public class DocumentFormController(IDocumentFormService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns an Online Form document of the parish with all its fields.
        /// </summary>
        /// <remarks>
        /// Purpose: The field editor of an Online Form.
        /// Request Flow: Client API GET -> DocumentFormController.GetDocumentForm() -> IDocumentFormService.GetFormAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor read it.
        /// Service Interaction: Calls IDocumentFormService.GetFormAsync().
        /// Response Details: Standard ResultArgs holding DocumentFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <returns>The form and its fields.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such Online Form in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.GetDocumentFormSummary, Description = ParishSwaggerOperationDocs.DocumentForm.GetDocumentFormDescription)]
        public async Task<IActionResult> GetDocumentForm([FromQuery] int documentId)
        {
            return ApiResultArgs(await service.GetFormAsync(documentId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the submissions of an Online Form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Submissions grid of an Online Form.
        /// Request Flow: Client API GET -> DocumentFormController.GetFormSubmissions() -> IDocumentFormService.GetSubmissionsAsync() -> Database.
        /// Validation Details: DocumentFormSubmissionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor read it.
        /// Service Interaction: Calls IDocumentFormService.GetSubmissionsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentFormSubmissionListResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The form, the optional status, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such Online Form in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFormSubmissions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.GetFormSubmissionsSummary, Description = ParishSwaggerOperationDocs.DocumentForm.GetFormSubmissionsDescription)]
        public async Task<IActionResult> GetFormSubmissions([FromQuery] DocumentFormSubmissionQueryDTO query)
        {
            return ApiResultArgs(await service.GetSubmissionsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one submission of an Online Form with its answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The submission detail view.
        /// Request Flow: Client API GET -> DocumentFormController.GetFormSubmission() -> IDocumentFormService.GetSubmissionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor read it.
        /// Service Interaction: Calls IDocumentFormService.GetSubmissionAsync().
        /// Response Details: Standard ResultArgs holding DocumentFormSubmissionResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The submission identifier.</param>
        /// <returns>The submission.</returns>
        /// <response code="200">The submission.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such submission in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFormSubmission)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.GetFormSubmissionSummary, Description = ParishSwaggerOperationDocs.DocumentForm.GetFormSubmissionDescription)]
        public async Task<IActionResult> GetFormSubmission([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSubmissionAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the submissions of an Online Form as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Excel button of the Submissions grid.
        /// Request Flow: Client API GET -> DocumentFormController.ExportFormSubmissions() -> IDocumentFormService.ExportSubmissionsAsync() -> Database.
        /// Validation Details: DocumentFormSubmissionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the response is never cached.
        /// Service Interaction: Calls IDocumentFormService.ExportSubmissionsAsync().
        /// Response Details: The workbook file with status 200, or a ResultArgs with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The form, the optional status, the search and the sort.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such Online Form in the parish.</response>
        /// <response code="422">Too many rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportFormSubmissions)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.ExportFormSubmissionsSummary, Description = ParishSwaggerOperationDocs.DocumentForm.ExportFormSubmissionsDescription)]
        public async Task<IActionResult> ExportFormSubmissions([FromQuery] DocumentFormSubmissionQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportSubmissionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the full field list of an Online Form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the field editor.
        /// Request Flow: Client API PUT -> DocumentFormController.SaveDocumentForm() -> IDocumentFormService.SaveFormAsync() -> Database.
        /// Validation Details: DocumentFormDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentFormService.SaveFormAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The document and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The fields were saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such Online Form in the parish.</response>
        /// <response code="422">A field changed type after answers, too many fields, an unknown field, or a published form without a field.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveDocumentForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.SaveDocumentFormSummary, Description = ParishSwaggerOperationDocs.DocumentForm.SaveDocumentFormDescription)]
        public async Task<IActionResult> SaveDocumentForm([FromBody] DocumentFormDTO input)
        {
            return ApiResultArgs(await service.SaveFormAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks a submission of an Online Form as reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark As Reviewed button of the submission detail.
        /// Request Flow: Client API PUT -> DocumentFormController.ReviewFormSubmission() -> IDocumentFormService.ReviewSubmissionAsync() -> Database.
        /// Validation Details: DocumentFormReviewDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentFormService.ReviewSubmissionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The submission identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The submission is reviewed.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such submission in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ReviewFormSubmission)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentForm.ReviewFormSubmissionSummary, Description = ParishSwaggerOperationDocs.DocumentForm.ReviewFormSubmissionDescription)]
        public async Task<IActionResult> ReviewFormSubmission([FromBody] DocumentFormReviewDTO input)
        {
            return ApiResultArgs(await service.ReviewSubmissionAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
