namespace CatholicConnect.AIAssistant.API.Controllers.AICustomerKey
{
    /// <summary>
    /// API controller for the AI Keys page of the Acutis portal (menu feature "AI Keys", its own right): the provider and platform key pickers and entering the client key of an
    /// AI Customer. Every action needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also save a key.
    /// Service Responsibility:
    /// - IAICustomerKeyService encrypts the key and applies the business rules and returns ResultArgs; the creator is the signed-in user, never a value of the request. A key is never returned.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Keys)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AICustomerKey.ControllerDescription)]
    public class AICustomerKeyController(IAICustomerKeyService service, IAIKeyTestService testService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the active providers.
        /// </summary>
        /// <remarks>
        /// Purpose: The provider picker of the Add Key form.
        /// Request Flow: Client API GET -> AICustomerKeyController.GetAIProviderList() -> IAICustomerKeyService.GetAIProviderListAsync() -> Database.
        /// Validation Details: None (no input); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerKeyService.GetAIProviderListAsync().
        /// Response Details: Standard ResultArgs holding a list of id, code, name and kind with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The active providers.</returns>
        /// <response code="200">The providers.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIProviderList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIProviderListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIProviderListDescription)]
        public async Task<IActionResult> GetAIProviderList()
        {
            return ApiResultArgs(await service.GetAIProviderListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the platform keys.
        /// </summary>
        /// <remarks>
        /// Purpose: The platform key picker of the AI Customer form.
        /// Request Flow: Client API GET -> AICustomerKeyController.GetAIPlatformKeyList() -> IAICustomerKeyService.GetAIPlatformKeyListAsync() -> Database.
        /// Validation Details: None (no input); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerKeyService.GetAIPlatformKeyListAsync().
        /// Response Details: Standard ResultArgs holding a list of id, label, providerId, providerName and status (never a key value) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The platform keys.</returns>
        /// <response code="200">The platform keys.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIPlatformKeyList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIPlatformKeyListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIPlatformKeyListDescription)]
        public async Task<IActionResult> GetAIPlatformKeyList()
        {
            return ApiResultArgs(await service.GetAIPlatformKeyListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of all keys, platform and client.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the AI Keys page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> AICustomerKeyController.GetAIKeyList() -> IAICustomerKeyService.GetAIKeyListAsync() -> Database.
        /// Validation Details: AIKeyQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerKeyService.GetAIKeyListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AIKeyItemResult (never a key value, cipher text or master key id) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIKeyList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIKeyListSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.GetAIKeyListDescription)]
        public async Task<IActionResult> GetAIKeyList([FromQuery] AIKeyQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIKeyListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the client key of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Key button of the AI Keys page.
        /// Request Flow: Client API POST -> AICustomerKeyController.SaveAICustomerKey() -> IAICustomerKeyService.SaveAICustomerKeyAsync() -> Database.
        /// Validation Details: AICustomerApiKeyDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer, which encrypts the key.
        /// Service Interaction: Calls IAICustomerKeyService.SaveAICustomerKeyAsync().
        /// Response Details: Standard ResultArgs holding the new key id with status 201, or 400, 401, 403, 404, 422, 500. The key is never in the response.
        /// </remarks>
        /// <param name="input">The account, provider, optional label and the plain key.</param>
        /// <returns>The new key identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form or the token limit is invalid, or the provider is not active.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The AI customer does not exist.</response>
        /// <response code="422">A chosen model is unknown, inactive or not a model of the provider.</response>
        /// <response code="500">Internal server error occurred, or the encryption key is not configured.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAICustomerKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.SaveAICustomerKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.SaveAICustomerKeyDescription)]
        public async Task<IActionResult> SaveAICustomerKey([FromBody] AICustomerApiKeyDTO input)
        {
            return ApiResultArgs(await service.SaveAICustomerKeyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Tests one key with a minimal request to its provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Test Connection button of the AI Keys page.
        /// Request Flow: Client API POST -> AICustomerKeyController.TestAIKey() -> IAIKeyTestService.TestAIKeyAsync() -> the provider adapter.
        /// Validation Details: AIKeyTestDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the service decrypts the key, sends a few tokens and sets the key Active (accepted) or Invalid (refused by the provider).
        /// Service Interaction: Calls IAIKeyTestService.TestAIKeyAsync().
        /// Response Details: Standard ResultArgs holding an AIKeyTestResult (isValid, status, errorKind, modelCode, token counts) with 200 when the provider accepted the key, 422 or 503 with the same
        /// body when it did not, or 400, 401, 403, 404, 500. The key is never in the response.
        /// </remarks>
        /// <param name="input">The key to test.</param>
        /// <returns>The test result.</returns>
        /// <response code="200">The provider accepted the key.</response>
        /// <response code="400">The key id is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The key does not exist.</response>
        /// <response code="422">The provider refused the key, has no adapter, has no model, or the key cannot be read.</response>
        /// <response code="500">Internal server error occurred.</response>
        /// <response code="503">The provider is busy or not reachable.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.TestAIKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.TestAIKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.TestAIKeyDescription)]
        public async Task<IActionResult> TestAIKey([FromBody] AIKeyTestDTO input)
        {
            return ApiResultArgs(await testService.TestAIKeyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a platform key.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Platform Key button of the AI Keys page.
        /// Request Flow: Client API POST -> AICustomerKeyController.AddAIPlatformKey() -> IAICustomerKeyService.AddAIPlatformKeyAsync() -> Database.
        /// Validation Details: AIPlatformKeyDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the AI Keys page.
        /// Business Logic: None at the controller level; delegates to the service layer, which encrypts the key.
        /// Service Interaction: Calls IAICustomerKeyService.AddAIPlatformKeyAsync().
        /// Response Details: Standard ResultArgs holding the key id with status 201, or 400, 401, 403, 409, 500. The key is never in the answer.
        /// </remarks>
        /// <param name="input">The provider, label and the plain key.</param>
        /// <returns>The key identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form or the token limit is invalid, or the provider is not active.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">A platform key of this provider already has this label.</response>
        /// <response code="422">A chosen model is unknown, inactive or not a model of the provider.</response>
        /// <response code="500">Internal server error occurred, or the encryption key is not configured.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.AddAIPlatformKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.AddAIPlatformKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.AddAIPlatformKeyDescription)]
        public async Task<IActionResult> AddAIPlatformKey([FromBody] AIPlatformKeyDTO input)
        {
            return ApiResultArgs(await service.AddAIPlatformKeyAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Enables or disables a key.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable and Disable buttons of the AI Keys page.
        /// Request Flow: Client API PUT -> AICustomerKeyController.UpdateAIKeyStatus() -> IAICustomerKeyService.UpdateAIKeyStatusAsync() -> Database.
        /// Validation Details: AIKeyStatusDTOValidator runs before the action (status 1 Active or 3 Disabled only); StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerKeyService.UpdateAIKeyStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The key identifier and the new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The status is not Active or Disabled.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">No such key.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIKeyStatus)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.UpdateAIKeyStatusSummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.UpdateAIKeyStatusDescription)]
        public async Task<IActionResult> UpdateAIKeyStatus([FromBody] AIKeyStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateAIKeyStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Edits a key: its label, its key value, its token limit and its models.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Key button of the AI Keys page and of the Keys table of AI Customers: change the Label, the API Key (optional; blank keeps the stored key), the Token Limit, the Limit Period and the models a key was bought for. The provider of a key never changes.
        /// Request Flow: Client API PUT -> AICustomerKeyController.UpdateAIKey() -> IAICustomerKeyService.UpdateAIKeyAsync() -> Database.
        /// Validation Details: AIKeyUpdateDTOValidator runs before the action (key id positive, label at most 100, a key value 8 to 512 characters with no whitespace or control character when given, limit 0 to 1,000,000,000,000, period 1 or 2, at most 50 distinct model ids, at most 20 valid distinct new model codes, at most 50 models in all); StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAICustomerKeyService.UpdateAIKeyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The key identifier, the label, the optional new API key, the token limit and period, the model ids and the optional new model codes.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form or the token limit is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">No such key.</response>
        /// <response code="409">A platform key of the provider already has this label.</response>
        /// <response code="422">A chosen model is unknown, inactive or not a model of the key's provider.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIKey)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AICustomerKey.UpdateAIKeySummary, Description = AIAssistantSwaggerOperationDocs.AICustomerKey.UpdateAIKeyDescription)]
        public async Task<IActionResult> UpdateAIKey([FromBody] AIKeyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIKeyAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
