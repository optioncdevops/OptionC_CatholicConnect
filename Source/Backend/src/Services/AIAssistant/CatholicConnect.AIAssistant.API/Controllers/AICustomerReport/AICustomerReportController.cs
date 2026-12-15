namespace CatholicConnect.AIAssistant.API.Controllers.AICustomerReport
{
    /// <summary>
    /// API controller for the AI Customer Report page of the Acutis portal (menu feature "AI Customer Report"). Every action needs a signed-in Acutis staff user with the right on the page; the only
    /// action reads. A row never holds chat text.
    /// Service Responsibility:
    /// - IAICustomerReportService converts the date range and returns ResultArgs.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.CustomerReport)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AICustomerReport.ControllerDescription)]
    public class AICustomerReportController(IAICustomerReportService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI customers with their usage in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The AI Customer Report grid: every AI customer, also those with no usage, with its switch, users, tokens, key limit and last use (server-side paging, sort and filters).
        /// Request Flow: Client API GET -> AICustomerReportController.GetAICustomerReport() -> IAICustomerReportService.GetAICustomerReportAsync() -> Database.
        /// Validation Details: AICustomerReportQueryDTOValidator runs before the action (both dates required, at most 400 days); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerReportService.GetAICustomerReportAsync().
        /// Response Details: Standard ResultArgs holding an AICustomerReportPageResult (items, totalCount and the totals of every matching customer) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page with its totals.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAICustomerReport)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerReport.GetAICustomerReportSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerReport.GetAICustomerReportDescription)]
        public async Task<IActionResult> GetAICustomerReport([FromQuery] AICustomerReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetAICustomerReportAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
