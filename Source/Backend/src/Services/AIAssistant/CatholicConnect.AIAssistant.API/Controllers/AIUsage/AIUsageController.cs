namespace CatholicConnect.AIAssistant.API.Controllers.AIUsage
{
    /// <summary>
    /// API controller for the usage reports of the AI Usage page of the Acutis portal (menu feature "AI Usage"). Every action needs a signed-in Acutis staff user with the right on the page; both
    /// actions only read. A usage row never holds chat text.
    /// Service Responsibility:
    /// - IAIUsageService converts the date range and returns ResultArgs.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Usage)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIUsage.ControllerDescription)]
    public class AIUsageController(IAIUsageService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the usage rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The usage grid of the AI Usage page (server-side paging, sort and filters).
        /// Request Flow: Client API GET -> AIUsageController.GetAIUsageList() -> IAIUsageService.GetAIUsageListAsync() -> Database.
        /// Validation Details: AIUsageQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIUsageService.GetAIUsageListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIUsageResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The filters, the date range and the paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIUsageList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIUsage.GetAIUsageListSummary, Description = AIAssistantSwaggerOperationDocs.AIUsage.GetAIUsageListDescription)]
        public async Task<IActionResult> GetAIUsageList([FromQuery] AIUsageQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIUsageListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the usage per account for a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The per-account summary of the AI Usage page: requests, weighted tokens and cost.
        /// Request Flow: Client API GET -> AIUsageController.GetAIUsageSummary() -> IAIUsageService.GetAIUsageSummaryAsync() -> Database.
        /// Validation Details: AIUsageSummaryQueryDTOValidator runs before the action (both dates required, at most 400 days); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIUsageService.GetAIUsageSummaryAsync().
        /// Response Details: Standard ResultArgs holding an AIUsageSummaryPageResult (items, totalCount and the totals of every matching account) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range and the paging columns.</param>
        /// <returns>The page with its totals.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIUsageSummary)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIUsage.GetAIUsageSummarySummary, Description = AIAssistantSwaggerOperationDocs.AIUsage.GetAIUsageSummaryDescription)]
        public async Task<IActionResult> GetAIUsageSummary([FromQuery] AIUsageSummaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIUsageSummaryAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
