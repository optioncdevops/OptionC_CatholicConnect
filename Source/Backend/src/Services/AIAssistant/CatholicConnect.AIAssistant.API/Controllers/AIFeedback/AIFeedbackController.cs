namespace CatholicConnect.AIAssistant.API.Controllers.AIFeedback
{
    /// <summary>
    /// API controller for the AI Feedback page of the Acutis portal (menu feature "AI Feedback"). Every action needs a signed-in Acutis staff user with the right on the page; all actions only read. No
    /// action returns the question or the answer of a chat.
    /// Service Responsibility:
    /// - IAIFeedbackService converts the date range and returns ResultArgs.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Feedback)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIFeedback.ControllerDescription)]
    public class AIFeedbackController(IAIFeedbackService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the summary of the ratings of a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the AI Feedback page: the thumbs, the helpful share, the ratings with a reason, the questions learned thanks to a thumbs up and the FAQ entries a thumbs down flagged.
        /// Request Flow: Client API GET -> AIFeedbackController.GetAIFeedbackSummary() -> IAIFeedbackService.GetAIFeedbackSummaryAsync() -> Database.
        /// Validation Details: AIFeedbackSummaryQueryDTOValidator runs before the action (both dates required, at most 400 days); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIFeedbackService.GetAIFeedbackSummaryAsync().
        /// Response Details: Standard ResultArgs holding an AIFeedbackSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range and the filters.</param>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIFeedbackSummary)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackSummarySummary, Description = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackSummaryDescription)]
        public async Task<IActionResult> GetAIFeedbackSummary([FromQuery] AIFeedbackSummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIFeedbackSummaryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the ratings.
        /// </summary>
        /// <remarks>
        /// Purpose: The ratings grid of the AI Feedback page: who rated which answer, when, with the typed reason; never the chat text (server-side paging, sort and filters).
        /// Request Flow: Client API GET -> AIFeedbackController.GetAIFeedbackList() -> IAIFeedbackService.GetAIFeedbackListAsync() -> Database.
        /// Validation Details: AIFeedbackListQueryDTOValidator runs before the action (both dates required, at most 400 days); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIFeedbackService.GetAIFeedbackListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIFeedbackListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIFeedbackList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackListSummary, Description = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackListDescription)]
        public async Task<IActionResult> GetAIFeedbackList([FromQuery] AIFeedbackListQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIFeedbackListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the questions the thumbs touched.
        /// </summary>
        /// <remarks>
        /// Purpose: The learning grid of the AI Feedback page: the questions that got thumbs and whether they were learned, are blocked or wait (server-side paging, sort and filters).
        /// Request Flow: Client API GET -> AIFeedbackController.GetAIFeedbackQuestionList() -> IAIFeedbackService.GetAIFeedbackQuestionListAsync() -> Database.
        /// Validation Details: AIFeedbackQuestionListQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIFeedbackService.GetAIFeedbackQuestionListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIFeedbackQuestionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIFeedbackQuestionList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackQuestionListSummary, Description = AIAssistantSwaggerOperationDocs.AIFeedback.GetAIFeedbackQuestionListDescription)]
        public async Task<IActionResult> GetAIFeedbackQuestionList([FromQuery] AIFeedbackQuestionListQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIFeedbackQuestionListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
