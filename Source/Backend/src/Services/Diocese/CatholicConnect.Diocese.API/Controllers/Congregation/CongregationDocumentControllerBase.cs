namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the document controllers of the Religious Men and Religious Women Congregations menus (decision RC11). Each derived controller fixes the type
    /// and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationDocumentService (DPCommon) applies the business rules, stores and serves the files and returns ResultArgs; the diocese and the user are the token's,
    ///   the type the controller's.
    /// </summary>
    /// <param name="service">The congregation document service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationDocumentControllerBase(ICongregationDocumentService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the documents of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationDocumentController.GetDocuments() -> ICongregationDocumentService.GetListAsync() -> Database.
        /// Validation Details: CongregationDocumentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationDocumentService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationDocumentListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and type filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDocuments)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentsSummary, Description = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentsDescription)]
        public async Task<IActionResult> GetDocuments([FromQuery] CongregationDocumentQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active congregation document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type select of the Upload Document dialog and the type filter of the Documents tab.
        /// Request Flow: Client API GET -> {Men|Women}CongregationDocumentController.GetDocumentTypeOptions() -> ICongregationDocumentService.GetTypeOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationDocumentService.GetTypeOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationLookupOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The document types.</returns>
        /// <response code="200">The document types.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDocumentTypeOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentTypeOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentTypeOptionsDescription)]
        public async Task<IActionResult> GetDocumentTypeOptions()
        {
            return ApiResultArgs(await service.GetTypeOptionsAsync(type), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the file of a document of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents tab (the file needs the bearer token, so a plain link cannot fetch it).
        /// Request Flow: Client API GET -> {Men|Women}CongregationDocumentController.GetDocumentFile() -> ICongregationDocumentService.GetFileAsync() -> Database and File folder.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationDocumentService.GetFileAsync() with the type.
        /// Response Details: The file with its stored content type, its original name and X-Content-Type-Options nosniff with status 200, or the ResultArgs envelope with 401,
        /// 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such document of the type in the diocese, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDocumentFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentFileSummary, Description = DioceseSwaggerOperationDocs.CongregationDocument.GetDocumentFileDescription)]
        public async Task<IActionResult> GetDocumentFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetFileAsync(type, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Uploads a document of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Upload Document dialog.
        /// Request Flow: Client API POST (multipart) -> {Men|Women}CongregationDocumentController.SaveDocument() -> ICongregationDocumentService.AddAsync() -> File folder and Database.
        /// Validation Details: CongregationDocumentDTOValidator runs before the action (PDF, JPEG or PNG by extension and signature, at most 5 MB); FeatureAccessFilter checks
        /// the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationDocumentService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The described fields and the file.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">No file, too large, not a PDF, JPEG or PNG, or another value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="422">The house belongs to another congregation or the type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveDocument)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationDocument.SaveDocumentSummary, Description = DioceseSwaggerOperationDocs.CongregationDocument.SaveDocumentDescription)]
        public async Task<IActionResult> SaveDocument([FromForm] CongregationDocumentDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document of a congregation of the type in the signed-in user's diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Documents tab.
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationDocumentController.DeleteDocument() -> ICongregationDocumentService.DeleteAsync() -> Database and File folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationDocumentService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such document of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteDocument)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationDocument.DeleteDocumentSummary, Description = DioceseSwaggerOperationDocs.CongregationDocument.DeleteDocumentDescription)]
        public async Task<IActionResult> DeleteDocument([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
