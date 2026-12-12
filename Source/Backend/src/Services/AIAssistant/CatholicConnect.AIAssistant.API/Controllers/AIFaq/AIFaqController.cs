namespace CatholicConnect.AIAssistant.API.Controllers.AIFaq
{
    /// <summary>
    /// API controller for the AI FAQ page of the Acutis portal (menu feature "AI FAQ", id 26): the FAQ answer store the chat answers from with no model tokens. Every action needs a signed-in Acutis staff
    /// user with the right on the page: Read Only may read, Read/Write may also add and change entries. An entry is never deleted: this controller has no delete action, an entry is retired.
    /// Service Responsibility:
    /// - IAIFaqService screens every answer with the safety rules of the chat, builds the keys and keyword sets, maps the outcomes of the FAQ procedure to status codes and messages; the staff user of a
    ///   change is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Faq)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIFaq.ControllerDescription)]
    public class AIFaqController(IAIFaqService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the FAQ entries.
        /// </summary>
        /// <remarks>
        /// Purpose: The FAQ grid of the AI FAQ page.
        /// Request Flow: Client API GET -> AIFaqController.GetAIFaqList() -> IAIFaqService.GetAIFaqListAsync() -> Database.
        /// Validation Details: AIFaqQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIFaqService.GetAIFaqListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIFaqListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIFaqList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFaq.GetAIFaqListSummary, Description = AIAssistantSwaggerOperationDocs.AIFaq.GetAIFaqListDescription)]
        public async Task<IActionResult> GetAIFaqList([FromQuery] AIFaqQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIFaqListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one FAQ entry with its answer and phrasings.
        /// </summary>
        /// <remarks>
        /// Purpose: The FAQ form and detail of the AI FAQ page.
        /// Request Flow: Client API GET -> AIFaqController.GetAIFaqById() -> IAIFaqService.GetAIFaqByIdAsync() -> Database.
        /// Validation Details: AIFaqIdDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIFaqService.GetAIFaqByIdAsync().
        /// Response Details: Standard ResultArgs holding an AIFaqResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The FAQ entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">The FAQ entry does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIFaqById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFaq.GetAIFaqByIdSummary, Description = AIAssistantSwaggerOperationDocs.AIFaq.GetAIFaqByIdDescription)]
        public async Task<IActionResult> GetAIFaqById([FromQuery] AIFaqIdDTO input)
        {
            return ApiResultArgs(await service.GetAIFaqByIdAsync(input), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a FAQ entry as a Draft.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add FAQ button of the AI FAQ page.
        /// Request Flow: Client API POST -> AIFaqController.AddAIFaq() -> IAIFaqService.AddAIFaqAsync() -> Database.
        /// Validation Details: AIFaqDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the entry starts as a Draft and activating it is a separate action.
        /// Service Interaction: Calls IAIFaqService.AddAIFaqAsync().
        /// Response Details: Standard ResultArgs holding the entry id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The entry.</param>
        /// <returns>The entry identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">The question or a phrase already exists for this portal, page and language.</response>
        /// <response code="422">The answer was refused by the safety rules, or the portal is unknown.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.AddAIFaq)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFaq.AddAIFaqSummary, Description = AIAssistantSwaggerOperationDocs.AIFaq.AddAIFaqDescription)]
        public async Task<IActionResult> AddAIFaq([FromBody] AIFaqDTO input)
        {
            return ApiResultArgs(await service.AddAIFaqAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a FAQ entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the FAQ form of the AI FAQ page.
        /// Request Flow: Client API PUT -> AIFaqController.UpdateAIFaq() -> IAIFaqService.UpdateAIFaqAsync() -> Database.
        /// Validation Details: AIFaqUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the phrasings are replaced and the entry is marked as reviewed against the current Published knowledge version.
        /// Service Interaction: Calls IAIFaqService.UpdateAIFaqAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The entry identifier and its new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The FAQ entry does not exist.</response>
        /// <response code="409">The question or a phrase already exists for this portal, page and language.</response>
        /// <response code="422">The answer was refused by the safety rules.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIFaq)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFaq.UpdateAIFaqSummary, Description = AIAssistantSwaggerOperationDocs.AIFaq.UpdateAIFaqDescription)]
        public async Task<IActionResult> UpdateAIFaq([FromBody] AIFaqUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIFaqAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the status of a FAQ entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate, Retire, Draft and Needs Review actions of the AI FAQ page.
        /// Request Flow: Client API PUT -> AIFaqController.UpdateAIFaqStatus() -> IAIFaqService.UpdateAIFaqStatusAsync() -> Database.
        /// Validation Details: AIFaqStatusDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; activating screens the answer with the safety rules of the chat.
        /// Service Interaction: Calls IAIFaqService.UpdateAIFaqStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The entry identifier and the new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated, or the entry already had this status.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The FAQ entry does not exist.</response>
        /// <response code="409">Leaving Retired would make a phrase used by two entries.</response>
        /// <response code="422">The answer was refused by the safety rules, or an entry with no answer cannot be activated.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIFaqStatus)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFaq.UpdateAIFaqStatusSummary, Description = AIAssistantSwaggerOperationDocs.AIFaq.UpdateAIFaqStatusDescription)]
        public async Task<IActionResult> UpdateAIFaqStatus([FromBody] AIFaqStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateAIFaqStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
