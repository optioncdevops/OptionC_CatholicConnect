namespace CatholicConnect.Institution.API.Controllers.InstitutionDocument
{
    /// <summary>
    /// API controller of the Documents page of the Institution portal (Institutions phase IN3). Every action needs an Institution token for an institution and the Documents right
    /// (FeatureAccessFilter: GET needs View or Manage, any other verb needs Manage); the institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - IInstitutionDocumentService lists, reads, uploads, edits, serves and deletes the institution's documents and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Documents)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.InstitutionDocument.ControllerDescription)]
    public class InstitutionDocumentController(IInstitutionDocumentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents list.
        /// Request Flow: Client API GET -> InstitutionDocumentController.GetDocuments() -> IInstitutionDocumentService.GetListAsync() -> Database.
        /// Validation Details: InstitutionDocumentQueryDTOValidator runs before the action; FeatureAccessFilter checks the Documents right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionDocumentResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and type filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Documents.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetDocuments)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentsSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentsDescription)]
        public async Task<IActionResult> GetDocuments([FromQuery] InstitutionDocumentQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one document of the institution with its notes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Document page.
        /// Request Flow: Client API GET -> InstitutionDocumentController.GetDocumentById() -> IInstitutionDocumentService.GetByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Documents right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionDocumentDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document.</returns>
        /// <response code="200">The document.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Documents.</response>
        /// <response code="404">Not a document of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetDocumentById)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentByIdSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentByIdDescription)]
        public async Task<IActionResult> GetDocumentById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the upload and edit pages and the type filter of the list.
        /// Request Flow: Client API GET -> InstitutionDocumentController.GetDocumentTypes() -> IInstitutionDocumentService.GetTypesAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Documents right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.GetTypesAsync().
        /// Response Details: Standard ResultArgs holding a list of InstitutionDocumentTypeResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The types.</returns>
        /// <response code="200">The types.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Documents.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetDocumentTypes)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentTypesSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentTypesDescription)]
        public async Task<IActionResult> GetDocumentTypes()
        {
            return ApiResultArgs(await service.GetTypesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the file of one document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents list, through an authorized call (the file folder is never a web folder).
        /// Request Flow: Client API GET -> InstitutionDocumentController.GetDocumentFile() -> IInstitutionDocumentService.GetFileAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the Documents right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.GetFileAsync().
        /// Response Details: The file (its stored content type, the client's file name) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Documents.</response>
        /// <response code="404">Not a document of the institution, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetDocumentFile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentFileSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.GetDocumentFileDescription)]
        public async Task<IActionResult> GetDocumentFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads a document of the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Upload Document page (multipart: the described fields and one file).
        /// Request Flow: Client API POST -> InstitutionDocumentController.SaveDocument() -> IInstitutionDocumentService.AddAsync() -> file folder and Database.
        /// Validation Details: InstitutionDocumentDTOValidator runs before the action; FeatureAccessFilter checks the Documents right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form or the file is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Documents.</response>
        /// <response code="404">The institution was not found.</response>
        /// <response code="422">The type or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveDocument)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.SaveDocumentSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.SaveDocumentDescription)]
        public async Task<IActionResult> SaveDocument([FromForm] InstitutionDocumentDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the described fields of a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Document page.
        /// Request Flow: Client API PUT -> InstitutionDocumentController.UpdateDocument() -> IInstitutionDocumentService.UpdateAsync() -> Database.
        /// Validation Details: InstitutionDocumentUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Documents right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The document and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Documents.</response>
        /// <response code="404">Not a document of the institution.</response>
        /// <response code="422">The type or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateDocument)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.UpdateDocumentSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.UpdateDocumentDescription)]
        public async Task<IActionResult> UpdateDocument([FromBody] InstitutionDocumentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document of the institution and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents list.
        /// Request Flow: Client API DELETE -> InstitutionDocumentController.DeleteDocument() -> IInstitutionDocumentService.DeleteAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the Documents right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionDocumentService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Documents.</response>
        /// <response code="404">Not a document of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteDocument)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.InstitutionDocument.DeleteDocumentSummary, Description = InstitutionSwaggerOperationDocs.InstitutionDocument.DeleteDocumentDescription)]
        public async Task<IActionResult> DeleteDocument([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
