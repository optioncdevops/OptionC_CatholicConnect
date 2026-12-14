namespace CatholicConnect.Seminary.API.Controllers.Application
{
    /// <summary>
    /// API controller of Admissions (feature 2; URD 7.3, 8.3, 9.2, 10.1): the applications of the entered seminary, their checklist and papers, the duplicate check, Accept and Return. Every
    /// action needs a Seminary Portal token with an entered seminary and the right on the feature (Read/Write for a change); Accept and Return also need the Formation Decisions group.
    /// Service Responsibility:
    /// - IApplicationService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Admissions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Application.ControllerDescription)]
    public class ApplicationController(IApplicationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the applications of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admissions list (server-side paging, search, sort and status filter).
        /// Request Flow: Client API GET -> ApplicationController.GetApplications() -> IApplicationService.GetListAsync() -> Database.
        /// Validation Details: ApplicationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ApplicationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplications)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationsSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationsDescription)]
        public async Task<IActionResult> GetApplications([FromQuery] ApplicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the number of applications of the entered seminary, in all and by status.
        /// </summary>
        /// <remarks>
        /// Purpose: The counts beside the tabs of the Admissions list.
        /// Request Flow: Client API GET -> ApplicationController.GetApplicationCounts() -> IApplicationService.GetCountsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetCountsAsync().
        /// Response Details: Standard ResultArgs holding an ApplicationCountsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplicationCounts)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationCountsSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationCountsDescription)]
        public async Task<IActionResult> GetApplicationCounts()
        {
            return ApiResultArgs(await service.GetCountsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one application with its checklist and activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The application page.
        /// Request Flow: Client API GET -> ApplicationController.GetApplication() -> IApplicationService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding an ApplicationDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The application.</param>
        /// <returns>The application.</returns>
        /// <response code="200">The application.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not an application of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplication)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationDescription)]
        public async Task<IActionResult> GetApplication(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Admissions forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The sponsor, Formator and year level choices.
        /// Request Flow: Client API GET -> ApplicationController.GetApplicationLookups() -> IApplicationService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding an ApplicationLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplicationLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationLookupsSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationLookupsDescription)]
        public async Task<IActionResult> GetApplicationLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the seminarians and applications of any seminary that may be the same person.
        /// </summary>
        /// <remarks>
        /// Purpose: The duplicate check of the Add Paper Application form.
        /// Request Flow: Client API GET -> ApplicationController.GetApplicationDuplicates() -> IApplicationService.GetDuplicatesAsync() -> Database.
        /// Validation Details: DuplicateQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetDuplicatesAsync().
        /// Response Details: Standard ResultArgs holding the DuplicateResult rows with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The name, date of birth and e-mail.</param>
        /// <returns>The rows.</returns>
        /// <response code="200">The rows (empty when there is no match).</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplicationDuplicates)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationDuplicatesSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationDuplicatesDescription)]
        public async Task<IActionResult> GetApplicationDuplicates([FromQuery] DuplicateQueryDTO query)
        {
            return ApiResultArgs(await service.GetDuplicatesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Downloads one paper of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download.
        /// Request Flow: Client API GET -> ApplicationController.GetApplicationDocument() -> IApplicationService.GetDocumentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Admissions; the Confidential Documents right is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetDocumentAsync().
        /// Response Details: The file (its content type and file name) with status 200, or a ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature, or a confidential paper without the Confidential Documents right.</response>
        /// <response code="404">Not a document of the seminary, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplicationDocument)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationDocumentSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationDocumentDescription)]
        public async Task<IActionResult> GetApplicationDocument(int documentId)
        {
            return ApiFileResultArgs(await service.GetDocumentAsync(documentId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Gives a signed, short-lived link to one paper of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Open a paper by URL in the browser.
        /// Request Flow: Client API GET -> ApplicationController.GetApplicationDocumentLink() -> IApplicationService.GetDocumentLinkAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Admissions; the Confidential Documents right is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.GetDocumentLinkAsync().
        /// Response Details: ResultArgs with a DocumentLinkResult (the browser opens {document base URL}/{relativePath}?token={token}) and 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="documentId">The document.</param>
        /// <returns>The link.</returns>
        /// <response code="200">The link.</response>
        /// <response code="403">No right on the feature, or a confidential paper without the Confidential Documents right.</response>
        /// <response code="404">Not a document of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetApplicationDocumentLink)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.GetApplicationDocumentLinkSummary, Description = SeminarySwaggerOperationDocs.Application.GetApplicationDocumentLinkDescription)]
        public async Task<IActionResult> GetApplicationDocumentLink(int documentId)
        {
            return ApiResultArgs(await service.GetDocumentLinkAsync(documentId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a paper application.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Paper Application.
        /// Request Flow: Client API POST -> ApplicationController.SaveApplication() -> IApplicationService.AddAsync() -> Database.
        /// Validation Details: ApplicationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The application.</param>
        /// <returns>The new id.</returns>
        /// <response code="201">The application was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Seminary.SaveApplication)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.SaveApplicationSummary, Description = SeminarySwaggerOperationDocs.Application.SaveApplicationDescription)]
        public async Task<IActionResult> SaveApplication([FromBody] ApplicationDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Attaches a paper to one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: Attach a paper (multipart form).
        /// Request Flow: Client API POST -> ApplicationController.SaveApplicationDocument() -> IApplicationService.AttachDocumentAsync() -> File folder and Database.
        /// Validation Details: ApplicationDocumentDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions; the type is checked from the file's first bytes.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.AttachDocumentAsync().
        /// Response Details: Standard ResultArgs holding the document id with status 201, or 400, 401, 403, 404, 415, 422, 500.
        /// </remarks>
        /// <param name="input">The checklist row and the file.</param>
        /// <returns>The document id.</returns>
        /// <response code="201">The paper was attached.</response>
        /// <response code="400">No file, or the values are invalid.</response>
        /// <response code="403">No Read/Write right, or a confidential item without the Confidential Documents right.</response>
        /// <response code="404">Not a checklist row of the seminary.</response>
        /// <response code="415">The file is not a PDF, JPG, PNG or WebP.</response>
        /// <response code="422">The application is already accepted or returned.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Seminary.SaveApplicationDocument)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.SaveApplicationDocumentSummary, Description = SeminarySwaggerOperationDocs.Application.SaveApplicationDocumentDescription)]
        public async Task<IActionResult> SaveApplicationDocument([FromForm] ApplicationDocumentDTO input)
        {
            return ApiResultArgs(await service.AttachDocumentAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status, note and expiry of one checklist row.
        /// </summary>
        /// <remarks>
        /// Purpose: The checklist.
        /// Request Flow: Client API PUT -> ApplicationController.UpdateChecklistItem() -> IApplicationService.UpdateItemAsync() -> Database.
        /// Validation Details: ChecklistItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.UpdateItemAsync().
        /// Response Details: Standard ResultArgs holding the new application status with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The row and its values.</param>
        /// <returns>The new application status.</returns>
        /// <response code="200">The row was changed.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right, or a confidential item without the Confidential Documents right.</response>
        /// <response code="404">Not a checklist row of the seminary.</response>
        /// <response code="422">The application is already accepted or returned.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.UpdateChecklistItem)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.UpdateChecklistItemSummary, Description = SeminarySwaggerOperationDocs.Application.UpdateChecklistItemDescription)]
        public async Task<IActionResult> UpdateChecklistItem([FromBody] ChecklistItemDTO input)
        {
            return ApiResultArgs(await service.UpdateItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the details of an open application.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Application.
        /// Request Flow: Client API PUT -> ApplicationController.UpdateApplication() -> IApplicationService.UpdateAsync() -> Database.
        /// Validation Details: ApplicationUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.UpdateAsync().
        /// Response Details: Standard ResultArgs holding the application id with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The application and its new details.</param>
        /// <returns>The application id.</returns>
        /// <response code="200">The application was changed.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right on Admissions.</response>
        /// <response code="404">Not an application of the seminary.</response>
        /// <response code="422">The application is already accepted or returned, or the state is not of the country.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.UpdateApplication)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.UpdateApplicationSummary, Description = SeminarySwaggerOperationDocs.Application.UpdateApplicationDescription)]
        public async Task<IActionResult> UpdateApplication([FromBody] ApplicationUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Accepts a Ready application.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept: the seminarian record is created.
        /// Request Flow: Client API PUT -> ApplicationController.AcceptApplication() -> IApplicationService.AcceptAsync() -> Database.
        /// Validation Details: AcceptApplicationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.AcceptAsync().
        /// Response Details: Standard ResultArgs holding the new seminarian id with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The application and the start.</param>
        /// <returns>The new seminarian id.</returns>
        /// <response code="200">The application was accepted.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not an application of the seminary.</response>
        /// <response code="422">The application is closed or not Ready.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Admissions, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.AcceptApplication)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.AcceptApplicationSummary, Description = SeminarySwaggerOperationDocs.Application.AcceptApplicationDescription)]
        public async Task<IActionResult> AcceptApplication([FromBody] AcceptApplicationDTO input)
        {
            return ApiResultArgs(await service.AcceptAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Returns an open application to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Return, with a reason.
        /// Request Flow: Client API PUT -> ApplicationController.ReturnApplication() -> IApplicationService.ReturnAsync() -> Database.
        /// Validation Details: ReturnApplicationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Admissions and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IApplicationService.ReturnAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The application and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The application was returned.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not an application of the seminary.</response>
        /// <response code="422">The application is already accepted or returned.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Admissions, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.ReturnApplication)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Application.ReturnApplicationSummary, Description = SeminarySwaggerOperationDocs.Application.ReturnApplicationDescription)]
        public async Task<IActionResult> ReturnApplication([FromBody] ReturnApplicationDTO input)
        {
            return ApiResultArgs(await service.ReturnAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
