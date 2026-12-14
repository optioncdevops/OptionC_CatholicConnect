namespace CatholicConnect.AIAssistant.API.Controllers.AIQuestion
{
    /// <summary>
    /// API controller for the top questions of the AI FAQ page of the Acutis portal (menu feature "AI FAQ", id 26): what portal users ask the assistant, counted with no user or organization attached, so staff
    /// can turn the most asked questions into FAQ entries. Every action needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also make an entry and dismiss a
    /// question. A question is dismissed, never deleted: this controller has no delete action.
    /// Service Responsibility:
    /// - IAIQuestionService maps the outcomes of the question statistics procedure to status codes and messages; the staff user of a change is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Faq)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIQuestion.ControllerDescription)]
    public class AIQuestionController(IAIQuestionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the asked questions, the most asked first.
        /// </summary>
        /// <remarks>
        /// Purpose: The top questions grid of the AI FAQ page.
        /// Request Flow: Client API GET -> AIQuestionController.GetAIQuestionList() -> IAIQuestionService.GetAIQuestionListAsync() -> Database.
        /// Validation Details: AIQuestionQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIQuestionService.GetAIQuestionListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIQuestionListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIQuestionList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIQuestion.GetAIQuestionListSummary, Description = AIAssistantSwaggerOperationDocs.AIQuestion.GetAIQuestionListDescription)]
        public async Task<IActionResult> GetAIQuestionList([FromQuery] AIQuestionQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIQuestionListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one asked question with its sample answer.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail of a top question on the AI FAQ page.
        /// Request Flow: Client API GET -> AIQuestionController.GetAIQuestionById() -> IAIQuestionService.GetAIQuestionByIdAsync() -> Database.
        /// Validation Details: AIQuestionIdDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIQuestionService.GetAIQuestionByIdAsync().
        /// Response Details: Standard ResultArgs holding an AIQuestionResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The question.</returns>
        /// <response code="200">The question.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">The question does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIQuestionById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIQuestion.GetAIQuestionByIdSummary, Description = AIAssistantSwaggerOperationDocs.AIQuestion.GetAIQuestionByIdDescription)]
        public async Task<IActionResult> GetAIQuestionById([FromQuery] AIQuestionIdDTO input)
        {
            return ApiResultArgs(await service.GetAIQuestionByIdAsync(input), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes a Draft FAQ entry from an asked question.
        /// </summary>
        /// <remarks>
        /// Purpose: The Make FAQ Entry button of the top questions list.
        /// Request Flow: Client API POST -> AIQuestionController.PromoteAIQuestion() -> IAIQuestionService.PromoteAIQuestionAsync() -> Database.
        /// Validation Details: AIQuestionIdDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the entry is a Draft and answers only after staff activate it.
        /// Service Interaction: Calls IAIQuestionService.PromoteAIQuestionAsync().
        /// Response Details: Standard ResultArgs holding the new FAQ entry id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The FAQ entry identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The question does not exist.</response>
        /// <response code="409">A FAQ entry was already made from the question, or the entry already exists.</response>
        /// <response code="422">No sample of the question is kept any more.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.PromoteAIQuestion)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIQuestion.PromoteAIQuestionSummary, Description = AIAssistantSwaggerOperationDocs.AIQuestion.PromoteAIQuestionDescription)]
        public async Task<IActionResult> PromoteAIQuestion([FromBody] AIQuestionIdDTO input)
        {
            return ApiResultArgs(await service.PromoteAIQuestionAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Hides an asked question from the top list, or shows it again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dismiss button of the top questions list.
        /// Request Flow: Client API PUT -> AIQuestionController.DismissAIQuestion() -> IAIQuestionService.DismissAIQuestionAsync() -> Database.
        /// Validation Details: AIQuestionDismissDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; nothing is deleted.
        /// Service Interaction: Calls IAIQuestionService.DismissAIQuestionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The statistic identifier and the new state.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated, or the question already was in this state.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The question does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.DismissAIQuestion)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIQuestion.DismissAIQuestionSummary, Description = AIAssistantSwaggerOperationDocs.AIQuestion.DismissAIQuestionDescription)]
        public async Task<IActionResult> DismissAIQuestion([FromBody] AIQuestionDismissDTO input)
        {
            return ApiResultArgs(await service.DismissAIQuestionAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
