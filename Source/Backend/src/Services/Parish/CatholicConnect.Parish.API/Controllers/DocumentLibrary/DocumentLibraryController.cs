namespace CatholicConnect.Parish.API.Controllers.DocumentLibrary
{
    /// <summary>
    /// API controller for the document library of the Parish microservice (menu "Document Library", feature 320, phase DC1): the document categories and the
    /// documents (View Only, View And Download or Link) with their files per language, stored under the service file root and served through this controller
    /// only. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change; the service also lets only the
    /// Parish Admin and the Pastor change the library (403 for any other role).
    /// Service Responsibility:
    /// - IDocumentLibraryService applies the business rules, checks and stores the files and returns ResultArgs; the parish, the user and the role are the token's.
    /// - Phase DC3 adds the family picker of the Selected Families audience, the form fields of a PDF file, the personalisation data keys and the field map of
    ///   a personalised document.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.DocumentLibrary)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.DocumentLibrary.ControllerDescription)]
    public class DocumentLibraryController(IDocumentLibraryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the document categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Categories grid of the Document Library (server-side paging, search, sort, the optional active filter).
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentCategories() -> IDocumentLibraryService.GetCategoriesAsync() -> Database.
        /// Validation Details: DocumentCategoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetCategoriesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentCategoryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional active filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentCategories)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategoriesSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategoriesDescription)]
        public async Task<IActionResult> GetDocumentCategories([FromQuery] DocumentCategoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetCategoriesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one document category of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The category edit form.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentCategory() -> IDocumentLibraryService.GetCategoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetCategoryAsync().
        /// Response Details: Standard ResultArgs holding DocumentCategoryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category.</returns>
        /// <response code="200">The category.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategorySummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategoryDescription)]
        public async Task<IActionResult> GetDocumentCategory([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCategoryAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories, languages, access modes and statuses of the document form.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the document form and the filters of the documents grid.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentCategoryOptions() -> IDocumentLibraryService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding DocumentLibraryOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentCategoryOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategoryOptionsSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentCategoryOptionsDescription)]
        public async Task<IActionResult> GetDocumentCategoryOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the documents of the parish, drafts included.
        /// </summary>
        /// <remarks>
        /// Purpose: The Documents grid of the Document Library (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> DocumentLibraryController.GetLibraryDocuments() -> IDocumentLibraryService.GetDocumentsAsync() -> Database.
        /// Validation Details: DocumentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetDocumentsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLibraryDocuments)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentsSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentsDescription)]
        public async Task<IActionResult> GetLibraryDocuments([FromQuery] DocumentQueryDTO query)
        {
            return ApiResultArgs(await service.GetDocumentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one document of the parish with its current files.
        /// </summary>
        /// <remarks>
        /// Purpose: The document edit form.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetLibraryDocument() -> IDocumentLibraryService.GetDocumentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetDocumentAsync().
        /// Response Details: Standard ResultArgs holding DocumentResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The document.</returns>
        /// <response code="200">The document.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such document in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLibraryDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentDescription)]
        public async Task<IActionResult> GetLibraryDocument([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetDocumentAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one file of a document of the parish inline.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff open a file from the document form to check it.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetLibraryDocumentFile() -> IDocumentLibraryService.GetDocumentFileAsync() -> Database and file store.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the response is never cached.
        /// Service Interaction: Calls IDocumentLibraryService.GetDocumentFileAsync().
        /// Response Details: The file bytes with their media type and no file name (inline), or a ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such file in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLibraryDocumentFile)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentFileSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetLibraryDocumentFileDescription)]
        public async Task<IActionResult> GetLibraryDocumentFile([FromQuery] int documentId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetDocumentFileAsync(documentId, fileId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of who previewed or downloaded a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activity panel of a document (phase DC2).
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentActivity() -> IDocumentLibraryService.GetDocumentActivityAsync() -> Database.
        /// Validation Details: DocumentActivityQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetDocumentActivityAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentActivityResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The document, the optional activity type (1 Preview, 2 Download) and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such document in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentActivity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentActivitySummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentActivityDescription)]
        public async Task<IActionResult> GetDocumentActivity([FromQuery] DocumentActivityQueryDTO query)
        {
            return ApiResultArgs(await service.GetDocumentActivityAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the portal pages a Link document may open.
        /// </summary>
        /// <remarks>
        /// Purpose: The portal page list of the document form (phase DC2); a link that starts with / must be one of these pages.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentPortalPages() -> IDocumentLibraryService.GetPortalPagesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetPortalPagesAsync().
        /// Response Details: Standard ResultArgs holding a list of DocumentPortalPageResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The pages.</returns>
        /// <response code="200">The pages.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentPortalPages)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentPortalPagesSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentPortalPagesDescription)]
        public async Task<IActionResult> GetDocumentPortalPages()
        {
            return ApiResultArgs(await service.GetPortalPagesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the document activity report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activity report of the Document Library (phase DC2).
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentActivityReport() -> IDocumentLibraryService.GetActivityReportAsync() -> Database.
        /// Validation Details: DocumentActivityReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetActivityReportAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentActivityReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The period (both days required, at most 366 days), the optional category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentActivityReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentActivityReportSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentActivityReportDescription)]
        public async Task<IActionResult> GetDocumentActivityReport([FromQuery] DocumentActivityReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetActivityReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the published documents that expire in the next 30 days.
        /// </summary>
        /// <remarks>
        /// Purpose: The Expiring Soon report of the Document Library (phase DC2).
        /// Request Flow: Client API GET -> DocumentLibraryController.GetExpiringDocuments() -> IDocumentLibraryService.GetExpiringDocumentsAsync() -> Database.
        /// Validation Details: ExpiringDocumentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDocumentLibraryService.GetExpiringDocumentsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ExpiringDocumentResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The optional category and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetExpiringDocuments)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetExpiringDocumentsSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetExpiringDocumentsDescription)]
        public async Task<IActionResult> GetExpiringDocuments([FromQuery] ExpiringDocumentQueryDTO query)
        {
            return ApiResultArgs(await service.GetExpiringDocumentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active families of the parish for the audience picker (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Selected Families audience of the document form.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentFamilies() -> IDocumentLibraryService.GetFamiliesAsync() -> Database.
        /// Validation Details: DocumentFamilyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor read the list.
        /// Service Interaction: Calls IDocumentLibraryService.GetFamiliesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DocumentFamilyPickResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentFamiliesSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentFamiliesDescription)]
        public async Task<IActionResult> GetDocumentFamilies([FromQuery] DocumentFamilyQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamiliesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the AcroForm fields of one PDF file of a document of the parish (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The field list of the field map editor of a personalised document.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetDocumentFormFields() -> IDocumentLibraryService.GetFormFieldsAsync() -> Database, file store and IPdfFormFiller.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service reads the file in memory and lets only the Parish Admin and the Pastor read it.
        /// Service Interaction: Calls IDocumentLibraryService.GetFormFieldsAsync().
        /// Response Details: Standard ResultArgs holding a list of PdfFormFieldResult with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The fields.</returns>
        /// <response code="200">The fields.</response>
        /// <response code="403">No right on the feature, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such file in the parish.</response>
        /// <response code="422">The file is not a PDF or cannot be read.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDocumentFormFields)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentFormFieldsSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetDocumentFormFieldsDescription)]
        public async Task<IActionResult> GetDocumentFormFields([FromQuery] int documentId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.GetFormFieldsAsync(documentId, fileId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data keys a field of a personalised PDF can be filled from (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The data key select of the field map editor.
        /// Request Flow: Client API GET -> DocumentLibraryController.GetPersonalisationKeys() -> IDocumentLibraryService.GetPersonalisationKeys().
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the list is fixed in code.
        /// Service Interaction: Calls IDocumentLibraryService.GetPersonalisationKeys().
        /// Response Details: Standard ResultArgs holding a list of DocumentPersonalisationKeyResult with status 200, or 401, 403.
        /// </remarks>
        /// <returns>The keys and their labels.</returns>
        /// <response code="200">The keys.</response>
        /// <response code="403">No right on the feature.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPersonalisationKeys)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.GetPersonalisationKeysSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.GetPersonalisationKeysDescription)]
        public IActionResult GetPersonalisationKeys()
        {
            return ApiResultArgs(service.GetPersonalisationKeys(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a document category.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Category form.
        /// Request Flow: Client API POST -> DocumentLibraryController.SaveDocumentCategory() -> IDocumentLibraryService.AddCategoryAsync() -> Database.
        /// Validation Details: DocumentCategoryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor add.
        /// Service Interaction: Calls IDocumentLibraryService.AddCategoryAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The category.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The category was added.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="409">The name is already used.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveDocumentCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentCategorySummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentCategoryDescription)]
        public async Task<IActionResult> SaveDocumentCategory([FromBody] DocumentCategoryDTO input)
        {
            return ApiResultArgs(await service.AddCategoryAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a document with its first file or its link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Document form (multipart).
        /// Request Flow: Client API POST -> DocumentLibraryController.SaveDocument() -> IDocumentLibraryService.AddDocumentAsync() -> file store and Database.
        /// Validation Details: DocumentDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service checks the file signature and lets only the Parish Admin and the Pastor add.
        /// Service Interaction: Calls IDocumentLibraryService.AddDocumentAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The document and its file.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The document was added.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="409">The title is already used or the featured limit is reached.</response>
        /// <response code="422">The file, the category or the language is not accepted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentDescription)]
        public async Task<IActionResult> SaveDocument([FromForm] DocumentDTO input)
        {
            return ApiResultArgs(await service.AddDocumentAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a document category.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Category form.
        /// Request Flow: Client API PUT -> DocumentLibraryController.UpdateDocumentCategory() -> IDocumentLibraryService.UpdateCategoryAsync() -> Database.
        /// Validation Details: DocumentCategoryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentLibraryService.UpdateCategoryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The category.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The category was updated.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="409">The name is already used.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateDocumentCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.UpdateDocumentCategorySummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.UpdateDocumentCategoryDescription)]
        public async Task<IActionResult> UpdateDocumentCategory([FromBody] DocumentCategoryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateCategoryAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a document and adds or replaces the file of one language.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Document form (multipart).
        /// Request Flow: Client API PUT -> DocumentLibraryController.UpdateDocument() -> IDocumentLibraryService.UpdateDocumentAsync() -> file store and Database.
        /// Validation Details: DocumentUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service checks the file signature and lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentLibraryService.UpdateDocumentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The document and an optional file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The document was updated.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such document in the parish.</response>
        /// <response code="409">The title is already used or the featured limit is reached.</response>
        /// <response code="422">The file, the category, the language, the files of the access mode or the portal page of the link are not accepted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.UpdateDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.UpdateDocumentDescription)]
        public async Task<IActionResult> UpdateDocument([FromForm] DocumentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateDocumentAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Publishes or unpublishes a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish and Unpublish actions of the documents grid.
        /// Request Flow: Client API PUT -> DocumentLibraryController.SetDocumentStatus() -> IDocumentLibraryService.SetDocumentStatusAsync() -> Database.
        /// Validation Details: DocumentStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentLibraryService.SetDocumentStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The document identifier and the status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The status was set.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such document in the parish.</response>
        /// <response code="409">The featured limit is reached.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SetDocumentStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.SetDocumentStatusSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.SetDocumentStatusDescription)]
        public async Task<IActionResult> SetDocumentStatus([FromBody] DocumentStatusDTO input)
        {
            return ApiResultArgs(await service.SetDocumentStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the field map of one current PDF file of a personalised document (phase DC3).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the field map editor.
        /// Request Flow: Client API PUT -> DocumentLibraryController.SaveDocumentFieldMap() -> IDocumentLibraryService.SaveFieldMapAsync() -> Database, file store and IPdfFormFiller.
        /// Validation Details: DocumentFieldMapDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service checks every field name against the PDF and lets only the Parish Admin and the Pastor change.
        /// Service Interaction: Calls IDocumentLibraryService.SaveFieldMapAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The document, the file and the rows (PDF field name, data key).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The map was saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such current file in the parish.</response>
        /// <response code="422">A field is not a text field of the PDF, the file is not a PDF, or the document is not personalised.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveDocumentFieldMap)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentFieldMapSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.SaveDocumentFieldMapDescription)]
        public async Task<IActionResult> SaveDocumentFieldMap([FromBody] DocumentFieldMapDTO input)
        {
            return ApiResultArgs(await service.SaveFieldMapAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a document category that holds no document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the categories grid.
        /// Request Flow: Client API DELETE -> DocumentLibraryController.DeleteDocumentCategory() -> IDocumentLibraryService.DeleteCategoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor delete.
        /// Service Interaction: Calls IDocumentLibraryService.DeleteCategoryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The category was deleted.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="409">The category has documents.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteDocumentCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.DeleteDocumentCategorySummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.DeleteDocumentCategoryDescription)]
        public async Task<IActionResult> DeleteDocumentCategory([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCategoryAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a document of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the documents grid.
        /// Request Flow: Client API DELETE -> DocumentLibraryController.DeleteDocument() -> IDocumentLibraryService.DeleteDocumentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor delete.
        /// Service Interaction: Calls IDocumentLibraryService.DeleteDocumentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The document identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The document was deleted.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such document in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteDocument)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.DeleteDocumentSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.DeleteDocumentDescription)]
        public async Task<IActionResult> DeleteDocument([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteDocumentAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes one current file of a document.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove action of a file row in the document form.
        /// Request Flow: Client API DELETE -> DocumentLibraryController.RemoveDocumentFile() -> IDocumentLibraryService.RemoveDocumentFileAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service lets only the Parish Admin and the Pastor remove.
        /// Service Interaction: Calls IDocumentLibraryService.RemoveDocumentFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The file was removed.</response>
        /// <response code="403">No Read/Write right, or not the Parish Admin or the Pastor.</response>
        /// <response code="404">No such file in the parish.</response>
        /// <response code="422">The document would keep no file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemoveDocumentFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DocumentLibrary.RemoveDocumentFileSummary, Description = ParishSwaggerOperationDocs.DocumentLibrary.RemoveDocumentFileDescription)]
        public async Task<IActionResult> RemoveDocumentFile([FromQuery] int documentId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.RemoveDocumentFileAsync(documentId, fileId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
