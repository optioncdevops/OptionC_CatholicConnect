namespace CatholicConnect.AIAssistant.Application.Services.AICustomer
{
    /// <summary>
    /// Business-logic implementation of IAICustomerService for the AIAssistant microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the AI Customers page, maps the procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class AICustomerService(IAICustomerRepository repository, UserContextData userContext, ILogger<AICustomerService> logger): IAICustomerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the AI Customers page (server-side paging, search, sort and filters).
        /// Request Flow: AICustomerController.GetAICustomerList() -> AICustomerService.GetAICustomerListAsync() -> IAICustomerRepository.GetAICustomerListAsync().
        /// Validation Details: AICustomerQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filters on as given (the validator owns the limits). Every row carries the status and its reason (StatusReason from the procedure); the API writes the sentence (StatusReasonText, empty for an Active or Warning customer).
        /// Repository Interaction: Calls IAICustomerRepository.GetAICustomerListAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAICustomerListAsync(AICustomerQueryDTO query)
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
                    var page = await repository.GetAICustomerListAsync(query);
                    foreach (var item in page.Items)
                    {
                        item.StatusReasonText = AICustomerStatusReasonTexts.GetText(item.StatusReason);
                    }

                    result.ResultData = page;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one AI Customer for the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit AI Customer form.
        /// Request Flow: AICustomerController.GetAICustomerById() -> AICustomerService.GetAICustomerByIdAsync() -> IAICustomerRepository.GetAICustomerByIdAsync().
        /// Validation Details: AICustomerKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An account that does not exist answers NotFound with "No record found.". The detail carries the status and its reason (Account.Status, StatusReason, StatusReasonText written here) and the Keys (own client keys and linked platform keys, the rows of GetAIAccountKeyList) next to the Models.
        /// Repository Interaction: Calls IAICustomerRepository.GetAICustomerByIdAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 4).
        /// Response Details: Success with "Data retrieved successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The account identifier.</param>
        /// <returns>ResultArgs containing the customer.</returns>
        public async Task<ResultArgs> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var detail = await repository.GetAICustomerByIdAsync(key);
                    detail?.Account.StatusReasonText = AICustomerStatusReasonTexts.GetText(detail.Account.StatusReason);

                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetByIdFailed, key.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active models staff can pick for a customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the model picker of the AI Customers form, before the account exists (a provider) or for an existing one (the providers of its keys).
        /// Request Flow: AICustomerController.GetAIAccountModelOptionList() -> AICustomerService.GetAIAccountModelOptionListAsync() -> IAICustomerRepository.GetAIAccountModelOptionListAsync().
        /// Validation Details: AIAccountModelOptionQueryDTOValidator ran before the action (the ids, when given, are positive); the request must carry a user.
        /// Business Logic: None; the list is a handful of active models per provider, so it is not paged. A provider given wins over a provider list (ProviderIds, comma separated), which wins over an account (the providers of its usable keys).
        /// Repository Interaction: Calls IAICustomerRepository.GetAIAccountModelOptionListAsync() (AIAssistant.usp_Model_Manage ActionId 6).
        /// Response Details: Success with "Data retrieved successfully." and the list (Id, DisplayName, ModelCode, SizeTier, ProviderId); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The provider, or the account whose key providers decide the models.</param>
        /// <returns>ResultArgs containing the list of AIAccountModelOptionResult.</returns>
        public async Task<ResultArgs> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query)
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
                    result.ResultData = await repository.GetAIAccountModelOptionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetModelOptionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the keys of one AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the key table of the AI Customers form: the customer's own client keys (history included) and the platform keys linked to it, each with its provider, status, the models it is restricted to and whether it is the key used for its provider.
        /// Request Flow: AICustomerController.GetAIAccountKeyList() -> AICustomerService.GetAIAccountKeyListAsync() -> IAICustomerRepository.GetAIAccountKeyListAsync().
        /// Validation Details: AIAccountKeyQueryDTOValidator ran before the action (the account is positive); the request must carry a user.
        /// Business Logic: None; the list is a handful of keys, so it is not paged. An account that does not exist or has no key answers an empty list. No key value, cipher text or master key id is ever part of a row.
        /// Repository Interaction: Calls IAICustomerRepository.GetAIAccountKeyListAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 7).
        /// Response Details: Success with "Data retrieved successfully." and the list of AIAccountKeyResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The account whose keys are listed.</param>
        /// <returns>ResultArgs containing the list of AIAccountKeyResult.</returns>
        public async Task<ResultArgs> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query)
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
                    result.ResultData = await repository.GetAIAccountKeyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetKeysFailed, query.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add AI Customer form.
        /// Request Flow: AICustomerController.SaveAICustomer() -> AICustomerService.AddAICustomerAsync() -> IAICustomerRepository.AddAICustomerAsync().
        /// Validation Details: AICustomerDTOValidator ran before the action; the request must carry a user. The assistant name and the tone are staff text that goes into the system prompt, so they are
        /// checked again here (defence in depth): a control character or an instruction that tries to change the rules (the pattern of RULES_NOT_CHANGEABLE) answers BadRequest.
        /// Business Logic: One account per diocese or parish, checked by the procedure inside the insert transaction: an existing account (-3) answers Conflict; a diocese or parish that does not exist (-1) answers NotFound; a chosen model that is unknown or inactive (-4) or a default that is not among the chosen models (-6) answers UnprocessableEntity with its own text; otherwise Created with the new id. KeyMode, PlatformCredentialId and FallbackToPlatform are accepted but IGNORED (the keys of a customer are added with SaveAICustomerKey and AddAIAccountPlatformKey and the customer save needs no key); a new customer has no key yet, so its models are accepted as they are and checked again when a key exists and at chat time. The models (ModelIds, DefaultModelId) are saved by the procedure in the same transaction as the account.
        /// Repository Interaction: Calls IAICustomerRepository.AddAICustomerAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the id; UnAuthorized; Conflict; NotFound; BadRequest; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAICustomerAsync(AICustomerDTO input)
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
                else if (AIChatPrompt.HasControlCharacter(input.AssistantName) || AIChatPrompt.HasControlCharacter(input.Tone))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AIChatPrompt.HasControlCharacter(input.AssistantName) ? AICustomerMessages.AssistantNameInvalidCharacters : AICustomerMessages.ToneInvalidCharacters;
                }
                else if (AIChatRuleEngine.ContainsRulesChange(input.AssistantName) || AIChatRuleEngine.ContainsRulesChange(input.Tone))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AICustomerMessages.AssistantTextRulesChange;
                }
                else
                {
                    var saved = await repository.AddAICustomerAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AICustomerOutcome.AddAlreadyExists => (ErrorCodes.Conflict, AICustomerMessages.AlreadyExists),
                        AICustomerOutcome.AddModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerMessages.ModelNotActive),
                        AICustomerOutcome.AddDefaultModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerMessages.DefaultModelInvalid),
                        _ => (ErrorCodes.NotFound, AICustomerMessages.CustomerNotFound)
                    };
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.SaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Links a platform key to an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Platform Key button of the key table of the AI Customers form: a platform key is shared by customers, so each customer needs its own assignment.
        /// Request Flow: AICustomerController.AddAIAccountPlatformKey() -> AICustomerService.AddAIAccountPlatformKeyAsync() -> IAICustomerRepository.AddAIAccountPlatformKeyAsync().
        /// Validation Details: AIAccountPlatformKeyDTOValidator ran before the action (account and key are positive); the request must carry a user; the signed-in staff user is the creator.
        /// Business Logic: The procedure checks, in one transaction, the account (-1 answers NotFound), that the credential is a platform key (-2 answers BadRequest), that it is Active (-3) and that its provider is active (-4) (both answer UnprocessableEntity); an inactive link is switched on again; a key that is already linked and active changes nothing (0 answers Success, idempotent); a new or re-activated link (1) answers Created.
        /// Repository Interaction: Calls IAICustomerRepository.AddAIAccountPlatformKeyAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 8).
        /// Response Details: Created with "Saved successfully."; Success with "Updated successfully." when nothing changed; UnAuthorized; NotFound; BadRequest; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and the platform key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input)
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
                    var linked = await repository.AddAIAccountPlatformKeyAsync(input);
                    (result.StatusCode, result.StatusMessage) = linked.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AIAccountKeyOutcome.Unchanged => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIAccountKeyOutcome.NotPlatformKey => (ErrorCodes.BadRequest, AICustomerMessages.PlatformCredentialInvalid),
                        AIAccountKeyOutcome.KeyNotActive => (ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyNotActive),
                        AIAccountKeyOutcome.ProviderNotActive => (ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyProviderNotActive),
                        _ => (ErrorCodes.NotFound, AICustomerMessages.AccountNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.LinkKeyFailed, input.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit AI Customer form.
        /// Request Flow: AICustomerController.UpdateAICustomer() -> AICustomerService.UpdateAICustomerAsync() -> IAICustomerRepository.UpdateAICustomerAsync().
        /// Validation Details: AICustomerUpdateDTOValidator ran before the action; the request must carry a user. The assistant name and the tone are staff text that goes into the system prompt, so they are
        /// checked again here (defence in depth): a control character or an instruction that tries to change the rules (the pattern of RULES_NOT_CHANGEABLE) answers BadRequest.
        /// Business Logic: An account that does not exist (no row changed) answers NotFound; a chosen model that is unknown or inactive (-2), a model of a provider the customer has no usable key for while it has a usable key (-3) or a default that is not among the chosen models (-4) answers UnprocessableEntity with its own text; otherwise Success. KeyMode, PlatformCredentialId and FallbackToPlatform are accepted but IGNORED and never written. ModelIds null leaves the saved models as they are, an empty list means all models, ids replace the saved models; all in the same transaction as the account.
        /// Repository Interaction: Calls IAICustomerRepository.UpdateAICustomerAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAICustomerAsync(AICustomerUpdateDTO input)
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
                else if (AIChatPrompt.HasControlCharacter(input.AssistantName) || AIChatPrompt.HasControlCharacter(input.Tone))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AIChatPrompt.HasControlCharacter(input.AssistantName) ? AICustomerMessages.AssistantNameInvalidCharacters : AICustomerMessages.ToneInvalidCharacters;
                }
                else if (AIChatRuleEngine.ContainsRulesChange(input.AssistantName) || AIChatRuleEngine.ContainsRulesChange(input.Tone))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AICustomerMessages.AssistantTextRulesChange;
                }
                else
                {
                    var updated = await repository.UpdateAICustomerAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AICustomerOutcome.UpdateModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerMessages.ModelNotActive),
                        AICustomerOutcome.UpdateModelWrongProvider => (ErrorCodes.UnprocessableEntity, AICustomerMessages.ModelWrongProvider),
                        AICustomerOutcome.UpdateDefaultModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerMessages.DefaultModelInvalid),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.UpdateFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches the link of a platform key on or off for an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The enable and unlink switch of a platform key row in the key table of the AI Customers form; unlinking never deletes the link.
        /// Request Flow: AICustomerController.UpdateAIAccountPlatformKey() -> AICustomerService.UpdateAIAccountPlatformKeyAsync() -> IAICustomerRepository.UpdateAIAccountPlatformKeyAsync().
        /// Validation Details: AIAccountPlatformKeyUpdateDTOValidator ran before the action (account and key are positive); the request must carry a user; the signed-in staff user is the updater.
        /// Business Logic: A customer that does not exist (-1) or a key that is not linked to it (0) answers NotFound; switching on a key that is no longer Active (-3) or whose provider is not active (-4) answers UnprocessableEntity; otherwise Success (also when the link already had that value: nothing is written).
        /// Repository Interaction: Calls IAICustomerRepository.UpdateAIAccountPlatformKeyAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 9).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account, the platform key and the new value of the link.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input)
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
                    var switched = await repository.UpdateAIAccountPlatformKeyAsync(input);
                    (result.StatusCode, result.StatusMessage) = switched.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIAccountKeyOutcome.Unchanged => (ErrorCodes.NotFound, AICustomerMessages.PlatformKeyLinkNotFound),
                        AIAccountKeyOutcome.KeyNotActive => (ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyNotActive),
                        AIAccountKeyOutcome.ProviderNotActive => (ErrorCodes.UnprocessableEntity, AICustomerMessages.PlatformKeyProviderNotActive),
                        _ => (ErrorCodes.NotFound, AICustomerMessages.AccountNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.UpdateKeyLinkFailed, input.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
