namespace CatholicConnect.AIAssistant.API.Controllers.AIAssistant
{
    /// <summary>
    /// API controller for the portal side of the AI assistant (the Diocese and Parish users). It is [Authorize] only and deliberately has no [StaffAccess]: the caller is a portal
    /// user (audience CatholicConnect.Clients), and the diocese, parish and user come from the verified token, never from the request.
    /// Service Responsibility:
    /// - IAIAssistantService decides whether the assistant is available to the signed-in user.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIAssistantControllerDescription)]
    public class AIAssistantController(IAIAssistantService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the assistant is available to the signed-in portal user.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide whether the portal shows the assistant icon, and fill the chat panel's name, greeting and language.
        /// Request Flow: Client API GET -> AIAssistantController.GetAIAssistantStatus() -> IAIAssistantService.GetAIAssistantStatusAsync() -> Database.
        /// Validation Details: None (no input); the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIAssistantService.GetAIAssistantStatusAsync().
        /// Response Details: Standard ResultArgs holding isAvailable, assistantName, greeting and language with status 200 (isAvailable false with empty texts when the assistant is not available), or 401, 500.
        /// </remarks>
        /// <returns>The assistant status of the user.</returns>
        /// <response code="200">The status.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIAssistantStatus)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIAssistantStatus.GetAIAssistantStatusSummary, Description = AIAssistantSwaggerOperationDocs.AIAssistantStatus.GetAIAssistantStatusDescription)]
        public async Task<IActionResult> GetAIAssistantStatus()
        {
            return ApiResultArgs(await service.GetAIAssistantStatusAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
