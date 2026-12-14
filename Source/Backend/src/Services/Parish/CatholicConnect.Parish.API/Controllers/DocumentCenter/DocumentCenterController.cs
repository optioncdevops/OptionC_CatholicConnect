namespace CatholicConnect.Parish.API.Controllers.DocumentCenter
{
    /// <summary>
    /// API controller for the Documents Center of the Parish microservice (menu "Documents Center" under My Family, feature 321, phase DC1): the published,
    /// live documents of the signed-in user's parish, their preview (inline, without the file name) and their download (View And Download documents only);
    /// phase DC2 adds the user's saved list (the star) and the user's downloads of the last 90 days. Every action needs a signed-in user with at least Read
    /// Only on the feature (the save and unsave actions change only the user's own list, so Read is enough for them too). Phase DC3 adds the Online Forms:
    /// read a live form, submit it (Read is enough: the user submits only the user's own answers) and the user's submissions.
    /// Service Responsibility:
    /// - IDocumentCenterService applies the business rules, reads the files, records the previews and downloads and returns ResultArgs; the parish is the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.DocumentsCenter)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.DocumentCenter.ControllerDescription)]
    public class DocumentCenterController(IDocumentCenterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the categories with their live document counts and the featured documents.
        /// </summary>
        /// <remarks>
        /// Purpose: The top of the Documents Center page (category cards and Featured Documents).
        /// Request Flow: Client API GET -> DocumentCenterController.GetDocumentCenterSummary() -> IDocumentCenterService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding DocumentCenterSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories and the featured documents.</returns>
        /// <response code="200">The overview.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentCenterSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.GetDocumentCenterSummarySummary, Description = ParishSwaggerOperationDocs.DocumentCenter.GetDocumentCenterSummaryDescription)]
        public async Task<IActionResult> GetDocumentCenterSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the live documents of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The All Documents list of the Documents Center (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> DocumentCenterController.GetCenterDocuments() -> IDocumentCenterService.GetDocumentsAsync() -> Database.
        /// Validation Details: CenterDocumentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.GetDocumentsAsync().
        /// Response Details: Standard ResultArgs holding a CenterDocumentPageResult (a PagedResult of CenterDocumentResult with IsSaved, and the office phone of an
        /// empty page) with status 200 (an empty page carries the empty-state message), or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional filters (SavedOnly keeps only the user's saved documents).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCenterDocuments)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.GetCenterDocumentsSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.GetCenterDocumentsDescription)]
        public async Task<IActionResult> GetCenterDocuments([FromQuery] CenterDocumentQueryDTO query)
        {
            return ApiResultArgs(await service.GetDocumentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the file of a live document inline and records the preview.
        /// </summary>
        /// <remarks>
        /// Purpose: The View action of the Documents Center (View Only and View And Download documents).
        /// Request Flow: Client API GET -> DocumentCenterController.PreviewDocument() -> IDocumentCenterService.PreviewDocumentAsync() -> Database and file store.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the response is never cached.
        /// Service Interaction: Calls IDocumentCenterService.PreviewDocumentAsync().
        /// Response Details: The file bytes with their media type and no file name (inline), or a ResultArgs with 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="languageId">The language of the file; none takes the default file.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such live document or file in the parish.</response>
        /// <response code="422">A Link document has no file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PreviewDocument)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.PreviewDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.PreviewDocumentDescription)]
        public async Task<IActionResult> PreviewDocument([FromQuery] int documentId, [FromQuery] int? languageId)
        {
            return ApiFileResultArgs(await service.PreviewDocumentAsync(documentId, languageId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the file of a live View And Download document as an attachment and records the download.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the Documents Center.
        /// Request Flow: Client API GET -> DocumentCenterController.DownloadDocument() -> IDocumentCenterService.DownloadDocumentAsync() -> Database and file store.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the response is never cached.
        /// Service Interaction: Calls IDocumentCenterService.DownloadDocumentAsync().
        /// Response Details: The file bytes with their media type and original file name (attachment), or a ResultArgs with 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="languageId">The language of the file; none takes the default file.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature, or a View Only document.</response>
        /// <response code="404">No such live document or file in the parish.</response>
        /// <response code="422">A Link document has no file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.DownloadDocument)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.DownloadDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.DownloadDocumentDescription)]
        public async Task<IActionResult> DownloadDocument([FromQuery] int documentId, [FromQuery] int? languageId)
        {
            return ApiFileResultArgs(await service.DownloadDocumentAsync(documentId, languageId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the signed-in user's downloads of the last 90 days.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Downloads view of the Documents Center.
        /// Request Flow: Client API GET -> DocumentCenterController.GetMyDownloads() -> IDocumentCenterService.GetMyDownloadsAsync() -> Database.
        /// Validation Details: MyDownloadQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.GetMyDownloadsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyDownloadResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values (sort newest or title).</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyDownloads)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.GetMyDownloadsSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.GetMyDownloadsDescription)]
        public async Task<IActionResult> GetMyDownloads([FromQuery] MyDownloadQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyDownloadsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a live Online Form of the parish with its active fields (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The fill-in page of an Online Form.
        /// Request Flow: Client API GET -> DocumentCenterController.GetCenterForm() -> IDocumentCenterService.GetFormAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.GetFormAsync().
        /// Response Details: Standard ResultArgs holding CenterFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such live form the user may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCenterForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.GetCenterFormSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.GetCenterFormDescription)]
        public async Task<IActionResult> GetCenterForm([FromQuery] int documentId)
        {
            return ApiResultArgs(await service.GetFormAsync(documentId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the signed-in user's form submissions (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The My Submissions view of the Documents Center.
        /// Request Flow: Client API GET -> DocumentCenterController.GetMyFormSubmissions() -> IDocumentCenterService.GetMyFormSubmissionsAsync() -> Database.
        /// Validation Details: MyFormSubmissionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.GetMyFormSubmissionsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyFormSubmissionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyFormSubmissions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.GetMyFormSubmissionsSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.GetMyFormSubmissionsDescription)]
        public async Task<IActionResult> GetMyFormSubmissions([FromQuery] MyFormSubmissionQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyFormSubmissionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live document of the parish to the signed-in user's saved list.
        /// </summary>
        /// <remarks>
        /// Purpose: The star of a document in the Documents Center.
        /// Request Flow: Client API POST -> DocumentCenterController.SaveCenterDocument() -> IDocumentCenterService.SaveDocumentAsync() -> Database.
        /// Validation Details: CenterDocumentSaveDTOValidator runs before the action; FeatureAccessFilter accepts Read Only (ReadIsEnough): the user changes only
        /// the user's own list, never parish data.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.SaveDocumentAsync().
        /// Response Details: Standard ResultArgs holding no data; status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The document.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved (also when it was already saved).</response>
        /// <response code="400">The document is missing.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such live document in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.DocumentsCenter, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.SaveCenterDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.SaveCenterDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.SaveCenterDocumentDescription)]
        public async Task<IActionResult> SaveCenterDocument([FromBody] CenterDocumentSaveDTO input)
        {
            return ApiResultArgs(await service.SaveDocumentAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Submits the signed-in user's answers to a live Online Form (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Submit button of an Online Form.
        /// Request Flow: Client API POST -> DocumentCenterController.SubmitCenterForm() -> IDocumentCenterService.SubmitFormAsync() -> Database.
        /// Validation Details: CenterFormSubmitDTOValidator runs before the action; FeatureAccessFilter accepts Read Only (ReadIsEnough): the user submits only the user's own answers.
        /// Business Logic: None at the controller level; the service checks every answer against its field.
        /// Service Interaction: Calls IDocumentCenterService.SubmitFormAsync().
        /// Response Details: Standard ResultArgs holding the new submission id with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The document and the answers.</param>
        /// <returns>The new submission identifier.</returns>
        /// <response code="201">The form was submitted.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such live form the user may see.</response>
        /// <response code="422">An answer does not fit its field, or the form changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.DocumentsCenter, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.SubmitCenterForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.SubmitCenterFormSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.SubmitCenterFormDescription)]
        public async Task<IActionResult> SubmitCenterForm([FromBody] CenterFormSubmitDTO input)
        {
            return ApiResultArgs(await service.SubmitFormAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a document from the signed-in user's saved list.
        /// </summary>
        /// <remarks>
        /// Purpose: Clear the star of a document in the Documents Center.
        /// Request Flow: Client API DELETE -> DocumentCenterController.UnsaveCenterDocument() -> IDocumentCenterService.UnsaveDocumentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter accepts Read Only (ReadIsEnough): the user changes only the user's own list.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentCenterService.UnsaveDocumentAsync().
        /// Response Details: Standard ResultArgs holding no data; status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed (also when it was not saved).</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The identifier is not positive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(ParishFeature.DocumentsCenter, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.UnsaveCenterDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentCenter.UnsaveCenterDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentCenter.UnsaveCenterDocumentDescription)]
        public async Task<IActionResult> UnsaveCenterDocument([FromQuery] int documentId)
        {
            return ApiResultArgs(await service.UnsaveDocumentAsync(documentId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
