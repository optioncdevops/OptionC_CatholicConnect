namespace CatholicConnect.AIAssistant.API.Controllers.AIKnowledge
{
    /// <summary>
    /// API controller for the AI Knowledge page of the Acutis portal (menu feature "AI Knowledge", id 24): review, edit and publish the knowledge catalog the assistant learns each portal from. Every action
    /// needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also create, edit, publish and discard. Only a Draft is ever changed; the Published version is
    /// the only one the chat reads and a publish is one transaction.
    /// Service Responsibility:
    /// - IAIKnowledgeService maps the outcomes of the catalog procedure to status codes and messages; the staff user of a change and of a publish is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Knowledge)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIKnowledge.ControllerDescription)]
    public class AIKnowledgeController(IAIKnowledgeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the knowledge versions.
        /// </summary>
        /// <remarks>
        /// Purpose: The version grid of the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgeVersionList() -> IAIKnowledgeService.GetAIKnowledgeVersionListAsync() -> Database.
        /// Validation Details: AIKnowledgeVersionQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgeVersionListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIKnowledgeVersionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The portal, status and version filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgeVersionList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeVersionListSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeVersionListDescription)]
        public async Task<IActionResult> GetAIKnowledgeVersionList([FromQuery] AIKnowledgeVersionQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKnowledgeVersionListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pages of a version.
        /// </summary>
        /// <remarks>
        /// Purpose: The page tree grid of a version on the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgePageList() -> IAIKnowledgeService.GetAIKnowledgePageListAsync() -> Database.
        /// Validation Details: AIKnowledgePageQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgePageListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIKnowledgePageResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The version, the parent filter and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgePageList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageListSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageListDescription)]
        public async Task<IActionResult> GetAIKnowledgePageList([FromQuery] AIKnowledgePageQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKnowledgePageListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of a version with its fields, actions, file rules and related pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The page detail panel of the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgePageById() -> IAIKnowledgeService.GetAIKnowledgePageByIdAsync() -> Database.
        /// Validation Details: AIKnowledgePageKeyDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgePageByIdAsync().
        /// Response Details: Standard ResultArgs holding an AIKnowledgePageFullResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The page with everything under it.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">The page does not exist in the version.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgePageById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageByIdSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageByIdDescription)]
        public async Task<IActionResult> GetAIKnowledgePageById([FromQuery] AIKnowledgePageKeyDTO key)
        {
            return ApiResultArgs(await service.GetAIKnowledgePageByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the differences between a version and the Published version of its portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The review panel of a Draft on the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgeDiff() -> IAIKnowledgeService.GetAIKnowledgeDiffAsync() -> Database.
        /// Validation Details: AIKnowledgeDiffQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgeDiffAsync().
        /// Response Details: Standard ResultArgs holding an AIKnowledgeDiffResult (the counts and a page of changed pages) with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The version and the paging columns.</param>
        /// <returns>The counts and the page of changed pages.</returns>
        /// <response code="200">The diff.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">The version does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgeDiff)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeDiffSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeDiffDescription)]
        public async Task<IActionResult> GetAIKnowledgeDiff([FromQuery] AIKnowledgeDiffQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKnowledgeDiffAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lines of the pack of one page that differ from the Published page.
        /// </summary>
        /// <remarks>
        /// Purpose: Shows which lines of a page the model would read differently after a publish.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgePageChangedLines() -> IAIKnowledgeService.GetAIKnowledgePageChangedLinesAsync() -> Database.
        /// Validation Details: AIKnowledgePageKeyDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgePageChangedLinesAsync().
        /// Response Details: Standard ResultArgs holding a list of AIKnowledgeLineResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The added and removed lines.</returns>
        /// <response code="200">The lines.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgePageChangedLines)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageChangedLinesSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgePageChangedLinesDescription)]
        public async Task<IActionResult> GetAIKnowledgePageChangedLines([FromQuery] AIKnowledgePageKeyDTO key)
        {
            return ApiResultArgs(await service.GetAIKnowledgePageChangedLinesAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the glossary of a version, or of the Published version of a portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The glossary grid of the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgeGlossaryList() -> IAIKnowledgeService.GetAIKnowledgeGlossaryListAsync() -> Database.
        /// Validation Details: AIKnowledgeGlossaryQueryDTOValidator runs before the action (a version or a portal is required); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgeGlossaryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIKnowledgeTermResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The version or portal and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgeGlossaryList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeGlossaryListSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeGlossaryListDescription)]
        public async Task<IActionResult> GetAIKnowledgeGlossaryList([FromQuery] AIKnowledgeGlossaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKnowledgeGlossaryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the freshness summary of every active portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The strip at the top of the AI Knowledge page: per portal, the pages the Published catalog does not cover, the orphaned and thin pages and the FAQ entries to review.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgeFreshness() -> IAIKnowledgeService.GetAIKnowledgeFreshnessAsync() -> Database.
        /// Validation Details: No input; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgeFreshnessAsync().
        /// Response Details: Standard ResultArgs holding a list of AIKnowledgeFreshnessSummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>One row per active portal.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgeFreshness)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeFreshnessSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeFreshnessDescription)]
        public async Task<IActionResult> GetAIKnowledgeFreshness()
        {
            return ApiResultArgs(await service.GetAIKnowledgeFreshnessAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pages that are out of date.
        /// </summary>
        /// <remarks>
        /// Purpose: The Out Of Date Pages table of the AI Knowledge page.
        /// Request Flow: Client API GET -> AIKnowledgeController.GetAIKnowledgeFreshnessList() -> IAIKnowledgeService.GetAIKnowledgeFreshnessListAsync() -> Database.
        /// Validation Details: AIKnowledgeFreshnessQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.GetAIKnowledgeFreshnessListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIKnowledgeFreshnessItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The portal and kind filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKnowledgeFreshnessList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeFreshnessListSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.GetAIKnowledgeFreshnessListDescription)]
        public async Task<IActionResult> GetAIKnowledgeFreshnessList([FromQuery] AIKnowledgeFreshnessQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKnowledgeFreshnessListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Draft for a portal, empty or as a copy of the Published version.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Draft button of the AI Knowledge page.
        /// Request Flow: Client API POST -> AIKnowledgeController.CreateAIKnowledgeDraft() -> IAIKnowledgeService.CreateAIKnowledgeDraftAsync() -> Database.
        /// Validation Details: AIKnowledgeDraftDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.CreateAIKnowledgeDraftAsync().
        /// Response Details: Standard ResultArgs holding the new version (id and version number) with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The portal, the build label and whether to copy the Published version.</param>
        /// <returns>The new version.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The portal does not exist or is not active.</response>
        /// <response code="409">The portal already has an open draft (its id is returned), or there is no published version to copy.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.CreateAIKnowledgeDraft)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.CreateAIKnowledgeDraftSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.CreateAIKnowledgeDraftDescription)]
        public async Task<IActionResult> CreateAIKnowledgeDraft([FromBody] AIKnowledgeDraftDTO input)
        {
            return ApiResultArgs(await service.CreateAIKnowledgeDraftAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds or changes one glossary term of a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Term button of the glossary of the AI Knowledge page.
        /// Request Flow: Client API POST -> AIKnowledgeController.SaveAIKnowledgeTerm() -> IAIKnowledgeService.SaveAIKnowledgeTermAsync() -> Database.
        /// Validation Details: AIKnowledgeTermDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.SaveAIKnowledgeTermAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The Draft and the term.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">The version is not a draft.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAIKnowledgeTerm)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.SaveAIKnowledgeTermSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.SaveAIKnowledgeTermDescription)]
        public async Task<IActionResult> SaveAIKnowledgeTerm([FromBody] AIKnowledgeTermDTO input)
        {
            return ApiResultArgs(await service.SaveAIKnowledgeTermAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Publishes a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish button of the AI Knowledge page.
        /// Request Flow: Client API POST -> AIKnowledgeController.PublishAIKnowledgeVersion() -> IAIKnowledgeService.PublishAIKnowledgeVersionAsync() -> Database.
        /// Validation Details: AIKnowledgeVersionIdDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the publisher is the signed-in user, read by the repository from the token.
        /// Service Interaction: Calls IAIKnowledgeService.PublishAIKnowledgeVersionAsync().
        /// Response Details: Standard ResultArgs holding the published version (number, previous version, page and term counts) with status 200, or 400 (no pages, or the problems list), 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The Draft.</param>
        /// <returns>The published version.</returns>
        /// <response code="200">Published.</response>
        /// <response code="400">The draft has no pages, or has problems (they are listed in the answer).</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">The version is not a draft, or the draft is identical to the published version.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.PublishAIKnowledgeVersion)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.PublishAIKnowledgeVersionSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.PublishAIKnowledgeVersionDescription)]
        public async Task<IActionResult> PublishAIKnowledgeVersion([FromBody] AIKnowledgeVersionIdDTO input)
        {
            return ApiResultArgs(await service.PublishAIKnowledgeVersionAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Discards a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discard Draft button of the AI Knowledge page.
        /// Request Flow: Client API POST -> AIKnowledgeController.DiscardAIKnowledgeDraft() -> IAIKnowledgeService.DiscardAIKnowledgeDraftAsync() -> Database.
        /// Validation Details: AIKnowledgeVersionIdDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.DiscardAIKnowledgeDraftAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The Draft.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Discarded.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">The version is not a draft.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.DiscardAIKnowledgeDraft)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.DiscardAIKnowledgeDraftSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.DiscardAIKnowledgeDraftDescription)]
        public async Task<IActionResult> DiscardAIKnowledgeDraft([FromBody] AIKnowledgeVersionIdDTO input)
        {
            return ApiResultArgs(await service.DiscardAIKnowledgeDraftAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Edits the staff text of one page of a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the page detail of the AI Knowledge page.
        /// Request Flow: Client API PUT -> AIKnowledgeController.UpdateAIKnowledgePage() -> IAIKnowledgeService.UpdateAIKnowledgePageAsync() -> Database.
        /// Validation Details: AIKnowledgePageUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.UpdateAIKnowledgePageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The page and its new texts.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The page does not exist in the version.</response>
        /// <response code="409">The version is not a draft.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIKnowledgePage)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.UpdateAIKnowledgePageSummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.UpdateAIKnowledgePageDescription)]
        public async Task<IActionResult> UpdateAIKnowledgePage([FromBody] AIKnowledgePageUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIKnowledgePageAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the sensitivity of one field of a Draft page.
        /// </summary>
        /// <remarks>
        /// Purpose: The sensitivity picker of a field in the page detail of the AI Knowledge page.
        /// Request Flow: Client API PUT -> AIKnowledgeController.UpdateAIKnowledgeFieldSensitivity() -> IAIKnowledgeService.UpdateAIKnowledgeFieldSensitivityAsync() -> Database.
        /// Validation Details: AIKnowledgeFieldSensitivityDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIKnowledgeService.UpdateAIKnowledgeFieldSensitivityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The field and its new sensitivity.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated, or nothing to change.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The page or the field does not exist.</response>
        /// <response code="409">The version is not a draft.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIKnowledgeFieldSensitivity)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIKnowledge.UpdateAIKnowledgeFieldSensitivitySummary, Description = AIAssistantSwaggerOperationDocs.AIKnowledge.UpdateAIKnowledgeFieldSensitivityDescription)]
        public async Task<IActionResult> UpdateAIKnowledgeFieldSensitivity([FromBody] AIKnowledgeFieldSensitivityDTO input)
        {
            return ApiResultArgs(await service.UpdateAIKnowledgeFieldSensitivityAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
