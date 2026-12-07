namespace CatholicConnect.AIAssistant.API.Controllers.AICustomer
{
    /// <summary>
    /// API controller for the AI Customers page of the Acutis portal (menu feature "AI Customers"): the dioceses and parishes with the AI assistant. Every action needs a signed-in
    /// Acutis staff user with the right on the page: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IAICustomerService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Customers)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AICustomer.ControllerDescription)]
    public class AICustomerController(IAICustomerService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the AI Customers page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> AICustomerController.GetAICustomerList() -> IAICustomerService.GetAICustomerListAsync() -> Database.
        /// Validation Details: AICustomerQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.GetAICustomerListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AICustomerItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAICustomerList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.GetAICustomerListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.GetAICustomerListDescription)]
        public async Task<IActionResult> GetAICustomerList([FromQuery] AICustomerQueryDTO query)
        {
            return ApiResultArgs(await service.GetAICustomerListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit AI Customer form.
        /// Request Flow: Client API GET -> AICustomerController.GetAICustomerById() -> IAICustomerService.GetAICustomerByIdAsync() -> Database.
        /// Validation Details: AICustomerKeyDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.GetAICustomerByIdAsync().
        /// Response Details: Standard ResultArgs holding an AICustomerDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The account identifier.</param>
        /// <returns>The customer.</returns>
        /// <response code="200">The customer.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="404">No such account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAICustomerById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.GetAICustomerByIdSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.GetAICustomerByIdDescription)]
        public async Task<IActionResult> GetAICustomerById([FromQuery] AICustomerKeyDTO key)
        {
            return ApiResultArgs(await service.GetAICustomerByIdAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add AI Customer form.
        /// Request Flow: Client API POST -> AICustomerController.SaveAICustomer() -> IAICustomerService.AddAICustomerAsync() -> Database.
        /// Validation Details: AICustomerDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.AddAICustomerAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The diocese or parish does not exist.</response>
        /// <response code="409">The diocese or parish already has an AI customer.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAICustomer)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.SaveAICustomerSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.SaveAICustomerDescription)]
        public async Task<IActionResult> SaveAICustomer([FromBody] AICustomerDTO input)
        {
            return ApiResultArgs(await service.AddAICustomerAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit AI Customer form.
        /// Request Flow: Client API PUT -> AICustomerController.UpdateAICustomer() -> IAICustomerService.UpdateAICustomerAsync() -> Database.
        /// Validation Details: AICustomerUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.UpdateAICustomerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">No such account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAICustomer)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.UpdateAICustomerSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.UpdateAICustomerDescription)]
        public async Task<IActionResult> UpdateAICustomer([FromBody] AICustomerUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAICustomerAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
