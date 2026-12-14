namespace CatholicConnect.AIAssistant.API.Controllers.AIRule
{
    /// <summary>
    /// API controller for the AI Rules page of the Acutis portal (menu feature "AI Rules", id 25): the guardrail rules of the assistant. Every action needs a signed-in Acutis staff user with the right on
    /// the page: Read Only may read, Read/Write may also add and change staff rules. The locked baseline rules can be read but never edited or switched off, and no rule is ever deleted: this controller has
    /// no delete action, and a change of a locked rule is refused with 403 and recorded in the rule history. Phase 1 has global rules only (at most scoped to a portal), never rules of one customer.
    /// Service Responsibility:
    /// - IAIRuleService maps the outcomes of the rule procedure to status codes and messages; the staff user of a change is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Rules)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIRule.ControllerDescription)]
    public class AIRuleController(IAIRuleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the rules.
        /// </summary>
        /// <remarks>
        /// Purpose: The rule grid of the AI Rules page.
        /// Request Flow: Client API GET -> AIRuleController.GetAIRuleList() -> IAIRuleService.GetAIRuleListAsync() -> Database.
        /// Validation Details: AIRuleQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIRuleService.GetAIRuleListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIRuleBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIRuleList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleListSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleListDescription)]
        public async Task<IActionResult> GetAIRuleList([FromQuery] AIRuleQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIRuleListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one rule with its texts and audit columns.
        /// </summary>
        /// <remarks>
        /// Purpose: The rule form and detail of the AI Rules page.
        /// Request Flow: Client API GET -> AIRuleController.GetAIRuleById() -> IAIRuleService.GetAIRuleByIdAsync() -> Database.
        /// Validation Details: AIRuleIdDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIRuleService.GetAIRuleByIdAsync().
        /// Response Details: Standard ResultArgs holding an AIRuleResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The rule identifier.</param>
        /// <returns>The rule.</returns>
        /// <response code="200">The rule.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">The rule does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIRuleById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleByIdSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleByIdDescription)]
        public async Task<IActionResult> GetAIRuleById([FromQuery] AIRuleIdDTO input)
        {
            return ApiResultArgs(await service.GetAIRuleByIdAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the history of a rule, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history panel of a rule on the AI Rules page.
        /// Request Flow: Client API GET -> AIRuleController.GetAIRuleHistoryList() -> IAIRuleService.GetAIRuleHistoryListAsync() -> Database.
        /// Validation Details: AIRuleHistoryQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIRuleService.GetAIRuleHistoryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIRuleHistoryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The rule and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIRuleHistoryList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleHistoryListSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.GetAIRuleHistoryListDescription)]
        public async Task<IActionResult> GetAIRuleHistoryList([FromQuery] AIRuleHistoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIRuleHistoryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the rules pack of the active rules as the chat reads it.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of the AI Rules page: the exact text the model receives as its rules.
        /// Request Flow: Client API GET -> AIRuleController.GetAIRulesPack() -> IAIRuleService.GetAIRulesPackAsync() -> Database.
        /// Validation Details: AIRulesPackQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIRuleService.GetAIRulesPackAsync().
        /// Response Details: Standard ResultArgs holding an AIRulesPackResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The portal, or none for every active rule.</param>
        /// <returns>The pack text, its legend and its size.</returns>
        /// <response code="200">The pack.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIRulesPack)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.GetAIRulesPackSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.GetAIRulesPackDescription)]
        public async Task<IActionResult> GetAIRulesPack([FromQuery] AIRulesPackQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIRulesPackAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff rule.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Rule button of the AI Rules page.
        /// Request Flow: Client API POST -> AIRuleController.SaveAIRule() -> IAIRuleService.SaveAIRuleAsync() -> Database.
        /// Validation Details: AIRuleDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; a rule added here is never locked.
        /// Service Interaction: Calls IAIRuleService.SaveAIRuleAsync().
        /// Response Details: Standard ResultArgs holding the rule id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The rule.</param>
        /// <returns>The rule identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">A rule with this code already exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAIRule)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.SaveAIRuleSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.SaveAIRuleDescription)]
        public async Task<IActionResult> SaveAIRule([FromBody] AIRuleDTO input)
        {
            return ApiResultArgs(await service.SaveAIRuleAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff rule.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the rule form of the AI Rules page.
        /// Request Flow: Client API PUT -> AIRuleController.UpdateAIRule() -> IAIRuleService.UpdateAIRuleAsync() -> Database.
        /// Validation Details: AIRuleUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; a locked rule is refused by the procedure and the attempt is recorded.
        /// Service Interaction: Calls IAIRuleService.UpdateAIRuleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The rule identifier and its new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page, or the rule is locked (This rule is locked and cannot be changed.).</response>
        /// <response code="404">The rule does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIRule)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.UpdateAIRuleSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.UpdateAIRuleDescription)]
        public async Task<IActionResult> UpdateAIRule([FromBody] AIRuleUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIRuleAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Switches a staff rule on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate and Deactivate buttons of the AI Rules page.
        /// Request Flow: Client API PUT -> AIRuleController.UpdateAIRuleStatus() -> IAIRuleService.UpdateAIRuleStatusAsync() -> Database.
        /// Validation Details: AIRuleStatusDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; a locked rule is refused by the procedure and the attempt is recorded.
        /// Service Interaction: Calls IAIRuleService.UpdateAIRuleStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The rule identifier and the new state.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated, or the rule already was in this state.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page, or the rule is locked (This rule is locked and cannot be changed.).</response>
        /// <response code="404">The rule does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIRuleStatus)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIRule.UpdateAIRuleStatusSummary, Description = AIAssistantSwaggerOperationDocs.AIRule.UpdateAIRuleStatusDescription)]
        public async Task<IActionResult> UpdateAIRuleStatus([FromBody] AIRuleStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateAIRuleStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
