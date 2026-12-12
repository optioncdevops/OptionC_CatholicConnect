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
    public class AICustomerController(IAICustomerService service, IAIKeyTestService testService): BaseController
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

        /// <summary>
        /// Lists the active models staff can pick for a customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the model picker of the AI Customers form, before the customer exists (a provider) or for an existing one.
        /// Request Flow: Client API GET -> AICustomerController.GetAIAccountModelOptionList() -> IAICustomerService.GetAIAccountModelOptionListAsync() -> Database.
        /// Validation Details: AIAccountModelOptionQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.GetAIAccountModelOptionListAsync().
        /// Response Details: Standard ResultArgs holding a list of AIAccountModelOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The provider, or the account whose key providers decide the models.</param>
        /// <returns>The active models with their size.</returns>
        /// <response code="200">The models.</response>
        /// <response code="400">An identifier is not valid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIAccountModelOptionList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.GetAIAccountModelOptionListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.GetAIAccountModelOptionListDescription)]
        public async Task<IActionResult> GetAIAccountModelOptionList([FromQuery] AIAccountModelOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIAccountModelOptionListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Lists the keys of one AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The key table of the AI Customers form: the customer's own client keys (history included) and the platform keys linked to it.
        /// Request Flow: Client API GET -> AICustomerController.GetAIAccountKeyList() -> IAICustomerService.GetAIAccountKeyListAsync() -> Database.
        /// Validation Details: AIAccountKeyQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.GetAIAccountKeyListAsync().
        /// Response Details: Standard ResultArgs holding a list of AIAccountKeyResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The account whose keys are listed.</param>
        /// <returns>The keys of the customer; no key value is ever returned.</returns>
        /// <response code="200">The keys.</response>
        /// <response code="400">The account is missing or not valid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIAccountKeyList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.GetAIAccountKeyListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.GetAIAccountKeyListDescription)]
        public async Task<IActionResult> GetAIAccountKeyList([FromQuery] AIAccountKeyQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIAccountKeyListAsync(query), APIHttpType.HttpGet);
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

        /// <summary>
        /// Sends one short test message through the key and provider of an AI customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Test Message button of the AI Customers page.
        /// Request Flow: Client API POST -> AICustomerController.SendAICustomerTestMessage() -> IAIKeyTestService.SendAICustomerTestMessageAsync() -> the provider adapter.
        /// Validation Details: AICustomerTestMessageDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the service runs the access chain for the account (no user check), calls the provider with the account's key and records the usage against the account.
        /// Service Interaction: Calls IAIKeyTestService.SendAICustomerTestMessageAsync().
        /// Response Details: Standard ResultArgs holding an AITestMessageResult (reply, model, the four token counts, weighted tokens) with 200, or 400, 401, 403, 404, 422, 500, 503.
        /// </remarks>
        /// <param name="input">The AI customer and the optional message.</param>
        /// <returns>The reply and the token counts.</returns>
        /// <response code="200">The provider answered.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The AI customer does not exist.</response>
        /// <response code="422">The customer cannot be used (switched off, no key, invalid key, token limit reached) or the provider refused the call.</response>
        /// <response code="500">Internal server error occurred.</response>
        /// <response code="503">The provider is busy or not reachable.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SendAICustomerTestMessage)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.SendAICustomerTestMessageSummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.SendAICustomerTestMessageDescription)]
        public async Task<IActionResult> SendAICustomerTestMessage([FromBody] AICustomerTestMessageDTO input)
        {
            return ApiResultArgs(await testService.SendAICustomerTestMessageAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Links a platform key to an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Platform Key button of the key table of the AI Customers form (a platform key is shared, so each customer needs its own assignment).
        /// Request Flow: Client API POST -> AICustomerController.AddAIAccountPlatformKey() -> IAICustomerService.AddAIAccountPlatformKeyAsync() -> Database.
        /// Validation Details: AIAccountPlatformKeyDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.AddAIAccountPlatformKeyAsync().
        /// Response Details: Standard ResultArgs with status 201 (linked), 200 (it already was), or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The account and the platform key.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Linked.</response>
        /// <response code="200">The key was already linked and active.</response>
        /// <response code="400">The request is invalid, or the credential is not a platform key.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The AI customer does not exist.</response>
        /// <response code="422">The platform key is not active or its provider is not active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.AddAIAccountPlatformKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.AddAIAccountPlatformKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.AddAIAccountPlatformKeyDescription)]
        public async Task<IActionResult> AddAIAccountPlatformKey([FromBody] AIAccountPlatformKeyDTO input)
        {
            return ApiResultArgs(await service.AddAIAccountPlatformKeyAsync(input), APIHttpType.HttpPost);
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

        /// <summary>
        /// Switches the link of a platform key on or off for an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The enable and unlink switch of a platform key row in the key table of the AI Customers form; unlinking keeps the link row.
        /// Request Flow: Client API PUT -> AICustomerController.UpdateAIAccountPlatformKey() -> IAICustomerService.UpdateAIAccountPlatformKeyAsync() -> Database.
        /// Validation Details: AIAccountPlatformKeyUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerService.UpdateAIAccountPlatformKeyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The account, the platform key and the new value of the link.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The AI customer does not exist, or the key is not linked to it.</response>
        /// <response code="422">Switching on: the platform key is not active or its provider is not active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIAccountPlatformKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomer.UpdateAIAccountPlatformKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomer.UpdateAIAccountPlatformKeyDescription)]
        public async Task<IActionResult> UpdateAIAccountPlatformKey([FromBody] AIAccountPlatformKeyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIAccountPlatformKeyAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
