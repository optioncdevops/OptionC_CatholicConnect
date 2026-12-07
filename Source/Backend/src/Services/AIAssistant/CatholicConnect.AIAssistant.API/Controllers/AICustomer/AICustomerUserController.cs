namespace CatholicConnect.AIAssistant.API.Controllers.AICustomer
{
    /// <summary>
    /// API controller for the users of an AI Customer on the AI Customers page of the Acutis portal: the users Acutis staff allow to use the assistant. Every action needs a
    /// signed-in Acutis staff user with the right on the AI Customers page: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IAICustomerUserService applies the business rules and returns ResultArgs; the user who grants or revokes is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Customers)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AICustomerUser.ControllerDescription)]
    public class AICustomerUserController(IAICustomerUserService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the candidate users of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The users grid on the Add and Edit AI Customer pages (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> AICustomerUserController.GetAICustomerUserList() -> IAICustomerUserService.GetAICustomerUserListAsync() -> Database.
        /// Validation Details: AICustomerUserQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerUserService.GetAICustomerUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AICustomerUserResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The account, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAICustomerUserList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerUser.GetAICustomerUserListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerUser.GetAICustomerUserListDescription)]
        public async Task<IActionResult> GetAICustomerUserList([FromQuery] AICustomerUserQueryDTO query)
        {
            return ApiResultArgs(await service.GetAICustomerUserListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the set of allowed users of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the users picked on the Add or Edit AI Customer page.
        /// Request Flow: Client API POST -> AICustomerUserController.SaveAICustomerUsers() -> IAICustomerUserService.SaveAICustomerUsersAsync() -> Database.
        /// Validation Details: AICustomerUserSetDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerUserService.SaveAICustomerUsersAsync().
        /// Response Details: Standard ResultArgs holding the number of users allowed or stopped with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account and the users that are allowed afterwards.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">No such account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAICustomerUsers)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerUser.SaveAICustomerUsersSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerUser.SaveAICustomerUsersDescription)]
        public async Task<IActionResult> SaveAICustomerUsers([FromBody] AICustomerUserSetDTO input)
        {
            return ApiResultArgs(await service.SaveAICustomerUsersAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Allows or stops one user of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The switch beside a user on the users grid.
        /// Request Flow: Client API PUT -> AICustomerUserController.UpdateAICustomerUser() -> IAICustomerUserService.UpdateAICustomerUserAsync() -> Database.
        /// Validation Details: AICustomerUserDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerUserService.UpdateAICustomerUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account, the user and whether the user is allowed.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">No such account, or the user is outside its scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAICustomerUser)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerUser.UpdateAICustomerUserSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerUser.UpdateAICustomerUserDescription)]
        public async Task<IActionResult> UpdateAICustomerUser([FromBody] AICustomerUserDTO input)
        {
            return ApiResultArgs(await service.UpdateAICustomerUserAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
