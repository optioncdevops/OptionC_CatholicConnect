namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Business-logic implementation of IAIProviderService for the AI Providers and Models page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, applies the base URL rule of the provider kind (https and a public address, except for an OpenAI compatible provider that may be local), maps the
    ///   procedure outcomes to catalog messages and explicit status codes, and logs failures. The staff user of every change is the signed-in user (in the repository). Models carry no price: the
    ///   usage is counted in tokens only. Nothing is deleted.
    /// </summary>
    public class AIProviderService(IAIProviderRepository repository, IAIProviderHostPolicy hostPolicy, UserContextData userContext, ILogger<AIProviderService> logger): IAIProviderService
    {
        #region GET Methods

        /// <summary>
        /// Returns the provider catalogue with the model counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the provider grid of the AI Providers and Models page.
        /// Request Flow: AIProviderController.GetAIProviderCatalogList() -> AIProviderService.GetAIProviderCatalogListAsync() -> IAIProviderRepository.GetAIProviderCatalogListAsync().
        /// Validation Details: The request must carry a user; the staff right was checked before the action.
        /// Business Logic: None; the catalogue is a handful of providers, so it is not paged.
        /// Repository Interaction: Calls IAIProviderRepository.GetAIProviderCatalogListAsync() (AIAssistant.usp_Provider_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of AIProviderCatalogResult.</returns>
        public async Task<ResultArgs> GetAIProviderCatalogListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAIProviderCatalogListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.GetCatalogFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the models of a provider, or of every provider.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the model grid of the AI Providers and Models page.
        /// Request Flow: AIProviderController.GetAIModelList() -> AIProviderService.GetAIModelListAsync() -> IAIProviderRepository.GetAIModelListAsync().
        /// Validation Details: AIModelQueryDTOValidator ran before the action (a provider id, when given, is positive); the request must carry a user.
        /// Business Logic: None; the models of a provider are a bounded reference list, so it is not paged.
        /// Repository Interaction: Calls IAIProviderRepository.GetAIModelListAsync() (AIAssistant.usp_Model_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The provider filter.</param>
        /// <returns>ResultArgs containing the list of AIModelResult.</returns>
        public async Task<ResultArgs> GetAIModelListAsync(AIModelQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAIModelListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.GetModelsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the token weights: the default row and the model overrides.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the token weight grid of the AI Providers and Models page.
        /// Request Flow: AIProviderController.GetAITokenWeightList() -> AIProviderService.GetAITokenWeightListAsync() -> IAIProviderRepository.GetAITokenWeightListAsync().
        /// Validation Details: The request must carry a user; the staff right was checked before the action.
        /// Business Logic: None; the default row and a few overrides, so it is not paged.
        /// Repository Interaction: Calls IAIProviderRepository.GetAITokenWeightListAsync() (AIAssistant.usp_TokenWeight_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of AITokenWeightResult.</returns>
        public async Task<ResultArgs> GetAITokenWeightListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAITokenWeightListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.GetWeightsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an OpenAI compatible provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Provider button of the AI Providers and Models page (xAI Grok, Groq, Mistral, DeepSeek, OpenRouter, Together and any other OpenAI compatible API).
        /// Request Flow: AIProviderController.AddAIProvider() -> AIProviderService.AddAIProviderAsync() -> IAIProviderRepository.AddAIProviderAsync().
        /// Validation Details: AIProviderAddDTOValidator ran before the action (a name up to 100, a code of a-z, 0-9 and hyphens up to 50, an https base URL up to 500 that passes OutboundUrlPolicy); the request must carry a user.
        /// Business Logic: Only the OpenAI compatible kind can be added: the kind is fixed here and never comes from the request. SSRF defence again, in the service: the base URL must pass OutboundUrlPolicy for a PUBLIC provider
        /// (https, no credentials, query or fragment, no private, loopback, link-local or metadata address), because the adapter refuses any other address when it calls. A code that already exists (-1) answers Conflict; a value the
        /// procedure refuses (-2) answers BadRequest. The new provider is Active and has an adapter. A provider is never deleted: staff deactivate it with the update.
        /// Repository Interaction: Calls IAIProviderRepository.AddAIProviderAsync() (AIAssistant.usp_Provider_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the provider id; UnAuthorized; BadRequest; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The name, code and base URL.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAIProviderAsync(AIProviderAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.Name = ConversionHelper.LimitText(input.Name, AIProviderLimits.ProviderNameMaxLength) ?? string.Empty;
                    input.Code = input.Code.Trim();
                    input.BaseUrl = ConversionHelper.LimitText(input.BaseUrl, AIProviderLimits.BaseUrlMaxLength) ?? string.Empty;
                    var problem = OutboundUrlPolicy.Evaluate(input.BaseUrl, false);
                    if (problem != OutboundUrlProblem.None)
                    {
                        result.StatusCode = ErrorCodes.BadRequest;
                        result.StatusMessage = AIProviderUrlMessage.For(problem);
                    }
                    else
                    {
                        var added = await repository.AddAIProviderAsync(input);
                        (result.StatusCode, result.StatusMessage) = added.Id switch
                        {
                            > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                            AIProviderAddOutcome.CodeExists => (ErrorCodes.Conflict, AIProviderMessages.CodeExists),
                            _ => (ErrorCodes.BadRequest, AIProviderMessages.ProviderNotAcceptable)
                        };
                        result.ResultData = added.Id > 0 ? added.Id : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.AddProviderFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }
        /// <summary>
        /// Adds a model to a provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Model button of the AI Providers and Models page.
        /// Request Flow: AIProviderController.SaveAIModel() -> AIProviderService.SaveAIModelAsync() -> IAIProviderRepository.SaveAIModelAsync().
        /// Validation Details: AIModelDTOValidator ran before the action (provider id, a model code of letters, digits and . _ - : / up to 100, a display name up to 100, limits 1 to 10 million, output limit
        /// not above the context window); the request must carry a user.
        /// Business Logic: The display name is trimmed. The procedure refuses an unknown provider (-1, NotFound) and a code the provider already has (-2, Conflict); the code is fixed once saved.
        /// Repository Interaction: Calls IAIProviderRepository.SaveAIModelAsync() (AIAssistant.usp_Model_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the model id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The provider, code, display name, flags and limits.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAIModelAsync(AIModelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.DisplayName = ConversionHelper.LimitText(input.DisplayName, AIProviderLimits.ModelNameMaxLength) ?? string.Empty;
                    var saved = await repository.SaveAIModelAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AIOutcome.Conflict => (ErrorCodes.Conflict, AIProviderMessages.ModelCodeExists),
                        _ => (ErrorCodes.NotFound, AIProviderMessages.ProviderNotFound)
                    };
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.SaveModelFailed, input.ProviderId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the display name, base URL and active flag of a provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the provider form on the AI Providers and Models page (switch a provider on or off, rename it, set its base URL).
        /// Request Flow: AIProviderController.UpdateAIProvider() -> AIProviderService.UpdateAIProviderAsync() -> IAIProviderRepository.GetAIProviderByIdAsync() and UpdateAIProviderAsync().
        /// Validation Details: AIProviderUpdateDTOValidator ran before the action (id, a name up to 100, a base URL up to 500 that passes OutboundUrlPolicy with local addresses allowed); the request
        /// must carry a user.
        /// Business Logic: SSRF defence, decided by the provider kind read from the database (never from the request): a public provider (Anthropic, OpenAI, Gemini) needs an https base URL that is not
        /// a private, loopback, link-local or metadata address, and no user name, password, query or fragment; an OpenAI compatible provider (kind 4) must have a base URL and may use http and a
        /// local or private address, but never a link-local, metadata or unspecified one. An empty URL for a public provider means its own public endpoint. Each public kind is also PINNED to its
        /// official host (api.anthropic.com for Anthropic) plus the hosts of AIChat:AllowedProviderHosts (IAIProviderHostPolicy): any other host answers 400 "This provider can only use its official
        /// address.", so a base URL typed on the page cannot send a stored key to another host. The adapter re-checks the pin and the resolved address of every call (OutboundUrlPolicy.IsPublicAddress).
        /// An unknown provider answers NotFound.
        /// Repository Interaction: Calls IAIProviderRepository.GetAIProviderByIdAsync() (usp_Provider_Manage ActionId 4) and UpdateAIProviderAsync() (ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; BadRequest with the URL message; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The provider and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIProviderAsync(AIProviderUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var provider = userContext.UserId > 0 ? await repository.GetAIProviderByIdAsync(input.Id) : null;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (provider is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIProviderMessages.ProviderNotFound;
                }
                else
                {
                    bool isLocalKind = provider.Kind == AIProviderKind.OpenAICompatible;
                    input.BaseUrl = ConversionHelper.LimitText(input.BaseUrl, AIProviderLimits.BaseUrlMaxLength);
                    input.Name = ConversionHelper.LimitText(input.Name, AIProviderLimits.ProviderNameMaxLength) ?? string.Empty;
                    var problem = input.BaseUrl is null && !isLocalKind ? OutboundUrlProblem.None : OutboundUrlPolicy.Evaluate(input.BaseUrl, isLocalKind);
                    if (problem != OutboundUrlProblem.None)
                    {
                        result.StatusCode = ErrorCodes.BadRequest;
                        result.StatusMessage = AIProviderUrlMessage.For(problem);
                    }
                    else if (!hostPolicy.IsAllowed(provider.Kind, input.BaseUrl))
                    {
                        AppLogger.LogWarning(logger, null, AIProviderLogMessages.HostNotAllowed, input.Id, userContext.UserId);
                        result.StatusCode = ErrorCodes.BadRequest;
                        result.StatusMessage = AIProviderMessages.BaseUrlHostNotAllowed;
                    }
                    else
                    {
                        var updated = await repository.UpdateAIProviderAsync(input);
                        (result.StatusCode, result.StatusMessage) = updated.RowsAffected > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, AIProviderMessages.ProviderNotFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.UpdateProviderFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the display name, flags, limits and active flag of a model.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the model form on the AI Providers and Models page (including switching a model off).
        /// Request Flow: AIProviderController.UpdateAIModel() -> AIProviderService.UpdateAIModelAsync() -> IAIProviderRepository.UpdateAIModelAsync().
        /// Validation Details: AIModelUpdateDTOValidator ran before the action (same bounds as adding a model, the model id positive); the request must carry a user.
        /// Business Logic: The display name is trimmed; the model code is fixed and cannot be changed; a model is made inactive, never deleted. A model that does not exist answers NotFound.
        /// Repository Interaction: Calls IAIProviderRepository.UpdateAIModelAsync() (AIAssistant.usp_Model_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The model and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIModelAsync(AIModelUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.DisplayName = ConversionHelper.LimitText(input.DisplayName, AIProviderLimits.ModelNameMaxLength) ?? string.Empty;
                    var updated = await repository.UpdateAIModelAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, AIProviderMessages.ModelNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.UpdateModelFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the token weights of the default row or of one model.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the token weight grid on the AI Providers and Models page.
        /// Request Flow: AIProviderController.UpdateAITokenWeight() -> AIProviderService.UpdateAITokenWeightAsync() -> IAIProviderRepository.UpdateAITokenWeightAsync().
        /// Validation Details: AITokenWeightDTOValidator ran before the action (each of the four weights from 0 to 10 with at most four decimals; a model id, when given, positive); the request must carry a user.
        /// Business Logic: A null model changes the default row that applies to every model without a row of its own; a model id creates or changes the override of that model (an unknown model, -1,
        /// answers NotFound). The new weights apply to calls recorded afterwards; recorded usage keeps the weights it was charged with.
        /// Repository Interaction: Calls IAIProviderRepository.UpdateAITokenWeightAsync() (AIAssistant.usp_TokenWeight_Manage ActionId 1).
        /// Response Details: Success with "Updated successfully." and the row id; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The model (null for the default row) and the four weights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAITokenWeightAsync(AITokenWeightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.UpdateAITokenWeightAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Id > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, AIProviderMessages.ModelNotFound);
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIProviderLogMessages.SaveWeightFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
