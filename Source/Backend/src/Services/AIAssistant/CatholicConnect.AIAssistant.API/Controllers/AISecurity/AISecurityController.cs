namespace CatholicConnect.AIAssistant.API.Controllers.AISecurity
{
    /// <summary>
    /// API controller for the AI Security page of the Acutis portal (menu feature "AI Security", id 29): the chat requests the assistant's rules blocked as forbidden attempts (working on the database,
    /// changing security settings or the assistant's rules, reaching another organization's information, harmful requests), with who asked, the diocese or parish, when, the category and an excerpt of the
    /// message. Every action needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also mark a request reviewed. A request is never deleted: this controller has
    /// no delete action.
    /// Service Responsibility:
    /// - IAISecurityService maps the outcomes of the security event procedure to status codes and messages; the reviewing staff user is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Security)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AISecurity.ControllerDescription)]
    public class AISecurityController(IAISecurityService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the blocked chat requests, the newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the AI Security page.
        /// Request Flow: Client API GET -> AISecurityController.GetAISecurityEventList() -> IAISecurityService.GetAISecurityEventListAsync() -> Database.
        /// Validation Details: AISecurityEventQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISecurityService.GetAISecurityEventListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AISecurityEventListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAISecurityEventList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISecurity.GetAISecurityEventListSummary, Description = AIAssistantSwaggerOperationDocs.AISecurity.GetAISecurityEventListDescription)]
        public async Task<IActionResult> GetAISecurityEventList([FromQuery] AISecurityEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetAISecurityEventListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the totals, the categories and the top users of a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The figures above the grid of the AI Security page.
        /// Request Flow: Client API GET -> AISecurityController.GetAISecuritySummary() -> IAISecurityService.GetAISecuritySummaryAsync() -> Database.
        /// Validation Details: AISecuritySummaryQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAISecurityService.GetAISecuritySummaryAsync().
        /// Response Details: Standard ResultArgs holding an AISecuritySummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range and the portal.</param>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAISecuritySummary)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISecurity.GetAISecuritySummarySummary, Description = AIAssistantSwaggerOperationDocs.AISecurity.GetAISecuritySummaryDescription)]
        public async Task<IActionResult> GetAISecuritySummary([FromQuery] AISecuritySummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetAISecuritySummaryAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a blocked request reviewed, or reopens it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Reviewed and Reopen buttons of the AI Security page.
        /// Request Flow: Client API PUT -> AISecurityController.ReviewAISecurityEvent() -> IAISecurityService.ReviewAISecurityEventAsync() -> Database.
        /// Validation Details: AISecurityReviewDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; nothing is deleted.
        /// Service Interaction: Calls IAISecurityService.ReviewAISecurityEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event, the new state and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated, or the request already was in this state.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The blocked request does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.ReviewAISecurityEvent)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AISecurity.ReviewAISecurityEventSummary, Description = AIAssistantSwaggerOperationDocs.AISecurity.ReviewAISecurityEventDescription)]
        public async Task<IActionResult> ReviewAISecurityEvent([FromBody] AISecurityReviewDTO input)
        {
            return ApiResultArgs(await service.ReviewAISecurityEventAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
