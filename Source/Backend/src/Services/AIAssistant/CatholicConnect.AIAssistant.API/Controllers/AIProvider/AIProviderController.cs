namespace CatholicConnect.AIAssistant.API.Controllers.AIProvider
{
    /// <summary>
    /// API controller for the AI Providers and Models page of the Acutis portal (menu feature "AI Providers and Models"): the provider catalogue, the models (no prices) and the
    /// token weights. Every action needs a signed-in Acutis staff user with the right on the page: Read Only may read, Read/Write may also change. Nothing is deleted.
    /// Service Responsibility:
    /// - IAIProviderService applies the business rules (the base URL rule of the provider kind) and returns ResultArgs; the staff user of a change is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [StaffAccess(AIAssistantFeature.Providers)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIProvider.ControllerDescription)]
    public class AIProviderController(IAIProviderService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the provider catalogue.
        /// </summary>
        /// <remarks>
        /// Purpose: The provider grid of the AI Providers and Models page.
        /// Request Flow: Client API GET -> AIProviderController.GetAIProviderCatalogList() -> IAIProviderService.GetAIProviderCatalogListAsync() -> Database.
        /// Validation Details: None (no input); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.GetAIProviderCatalogListAsync().
        /// Response Details: Standard ResultArgs holding a list of AIProviderCatalogResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The providers with their model counts.</returns>
        /// <response code="200">The providers.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIProviderCatalogList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.GetAIProviderCatalogListSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.GetAIProviderCatalogListDescription)]
        public async Task<IActionResult> GetAIProviderCatalogList()
        {
            return ApiResultArgs(await service.GetAIProviderCatalogListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the models of a provider, or of every provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The model grid of the AI Providers and Models page.
        /// Request Flow: Client API GET -> AIProviderController.GetAIModelList() -> IAIProviderService.GetAIModelListAsync() -> Database.
        /// Validation Details: AIModelQueryDTOValidator runs before the action; StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.GetAIModelListAsync().
        /// Response Details: Standard ResultArgs holding a list of AIModelResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The provider filter.</param>
        /// <returns>The models.</returns>
        /// <response code="200">The models.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIModelList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.GetAIModelListSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.GetAIModelListDescription)]
        public async Task<IActionResult> GetAIModelList([FromQuery] AIModelQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIModelListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the token weights.
        /// </summary>
        /// <remarks>
        /// Purpose: The token weight grid of the AI Providers and Models page.
        /// Request Flow: Client API GET -> AIProviderController.GetAITokenWeightList() -> IAIProviderService.GetAITokenWeightListAsync() -> Database.
        /// Validation Details: None (no input); StaffAccessFilter checks the token and the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.GetAITokenWeightListAsync().
        /// Response Details: Standard ResultArgs holding a list of AITokenWeightResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The default weights and the model overrides.</returns>
        /// <response code="200">The weights.</response>
        /// <response code="403">Not an Acutis token, or no right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAITokenWeightList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.GetAITokenWeightListSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.GetAITokenWeightListDescription)]
        public async Task<IActionResult> GetAITokenWeightList()
        {
            return ApiResultArgs(await service.GetAITokenWeightListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a model to a provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Model button of the AI Providers and Models page.
        /// Request Flow: Client API POST -> AIProviderController.SaveAIModel() -> IAIProviderService.SaveAIModelAsync() -> Database.
        /// Validation Details: AIModelDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.SaveAIModelAsync().
        /// Response Details: Standard ResultArgs holding the model id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The provider, code, display name, flags and limits.</param>
        /// <returns>The model identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The provider does not exist.</response>
        /// <response code="409">The model code already exists for the provider.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.SaveAIModel)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.SaveAIModelSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.SaveAIModelDescription)]
        public async Task<IActionResult> SaveAIModel([FromBody] AIModelDTO input)
        {
            return ApiResultArgs(await service.SaveAIModelAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds an OpenAI compatible provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Provider button of the AI Providers and Models page.
        /// Request Flow: Client API POST -> AIProviderController.AddAIProvider() -> IAIProviderService.AddAIProviderAsync() -> Database.
        /// Validation Details: AIProviderAddDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.AddAIProviderAsync().
        /// Response Details: Standard ResultArgs holding the provider id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The name, code and https base URL.</param>
        /// <returns>The provider identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid or the address is not allowed.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="409">A provider with this code already exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.AIAssistant.AddAIProvider)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.AddAIProviderSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.AddAIProviderDescription)]
        public async Task<IActionResult> AddAIProvider([FromBody] AIProviderAddDTO input)
        {
            return ApiResultArgs(await service.AddAIProviderAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the provider form on the AI Providers and Models page.
        /// Request Flow: Client API PUT -> AIProviderController.UpdateAIProvider() -> IAIProviderService.UpdateAIProviderAsync() -> Database.
        /// Validation Details: AIProviderUpdateDTOValidator runs before the action (the base URL shape and the never-allowed addresses); StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; the service applies the base URL rule of the provider kind.
        /// Service Interaction: Calls IAIProviderService.UpdateAIProviderAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The provider identifier, display name, base URL and active flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid, or the base URL is not allowed for this provider.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The provider does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIProvider)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAIProviderSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAIProviderDescription)]
        public async Task<IActionResult> UpdateAIProvider([FromBody] AIProviderUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIProviderAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes a model.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the model form on the AI Providers and Models page.
        /// Request Flow: Client API PUT -> AIProviderController.UpdateAIModel() -> IAIProviderService.UpdateAIModelAsync() -> Database.
        /// Validation Details: AIModelUpdateDTOValidator runs before the action; StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.UpdateAIModelAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The model identifier, display name, flags, limits and active flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The model does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAIModel)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAIModelSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAIModelDescription)]
        public async Task<IActionResult> UpdateAIModel([FromBody] AIModelUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAIModelAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the token weights of the default row or of one model.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the token weight grid on the AI Providers and Models page.
        /// Request Flow: Client API PUT -> AIProviderController.UpdateAITokenWeight() -> IAIProviderService.UpdateAITokenWeightAsync() -> Database.
        /// Validation Details: AITokenWeightDTOValidator runs before the action (each weight 0 to 10); StaffAccessFilter checks the token and Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIProviderService.UpdateAITokenWeightAsync().
        /// Response Details: Standard ResultArgs holding the row id with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The model (null for the default row) and the four weights.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A weight is outside 0 to 10.</response>
        /// <response code="403">Not an Acutis token, or no Read/Write right on the page.</response>
        /// <response code="404">The model does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.AIAssistant.UpdateAITokenWeight)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAITokenWeightSummary, Description = AIAssistantSwaggerOperationDocs.AIProvider.UpdateAITokenWeightDescription)]
        public async Task<IActionResult> UpdateAITokenWeight([FromBody] AITokenWeightDTO input)
        {
            return ApiResultArgs(await service.UpdateAITokenWeightAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
