namespace CatholicConnect.AIAssistant.Application.Services.AICustomerKey
{
    /// <summary>
    /// Business-logic implementation of IAICustomerKeyService for the AI Keys page (client keys and platform keys).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, encrypts a client key or a platform key with IAIKeyEncryptionService before it goes anywhere, maps the procedure outcomes to catalog messages and explicit
    ///   status codes, and logs failures. The plain key is never logged, returned, stored or put in an exception message; the creator is the signed-in staff user (in the repository).
    /// </summary>
    public class AICustomerKeyService(IAICustomerKeyRepository repository, IAIKeyEncryptionService encryption, UserContextData userContext, ILogger<AICustomerKeyService> logger): IAICustomerKeyService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active providers for the provider picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the provider picker of the Add Key form.
        /// Request Flow: AICustomerKeyController.GetAIProviderList() -> AICustomerKeyService.GetAIProviderListAsync() -> IAICustomerKeyRepository.GetAIProviderListAsync().
        /// Validation Details: The request must carry a user; the staff right was checked before the action.
        /// Business Logic: None; the list is a handful of active providers, so it is not paged.
        /// Repository Interaction: Calls IAICustomerKeyRepository.GetAIProviderListAsync() (QueryText.AIProviderListActive).
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetAIProviderListAsync()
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
                    result.ResultData = await repository.GetAIProviderListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.GetProvidersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the platform keys for the platform key picker, never a key value.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the platform key picker of the AI Customer form.
        /// Request Flow: AICustomerKeyController.GetAIPlatformKeyList() -> AICustomerKeyService.GetAIPlatformKeyListAsync() -> IAICustomerKeyRepository.GetAIPlatformKeyListAsync().
        /// Validation Details: The request must carry a user; the staff right was checked before the action.
        /// Business Logic: None; the list is the few platform keys, so it is not paged.
        /// Repository Interaction: Calls IAICustomerKeyRepository.GetAIPlatformKeyListAsync() (AIAssistant.usp_ApiCredential_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the list; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetAIPlatformKeyListAsync()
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
                    result.ResultData = await repository.GetAIPlatformKeyListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.GetPlatformKeysFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of all keys, platform and client, never a key value.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the key grid of the AI Keys page (server-side paging, search, sort and filters).
        /// Request Flow: AICustomerKeyController.GetAIKeyList() -> AICustomerKeyService.GetAIKeyListAsync() -> IAICustomerKeyRepository.GetAIKeyListAsync().
        /// Validation Details: AIKeyQueryDTOValidator ran before the action (paging, search and sort column, the filters positive, source 1 or 2, status 1 to 3); the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filters on as given. The row has the account name, provider, label, last four characters, status, last validated and expiry; the cipher text,
        /// the master key id and the settings entry name are never selected.
        /// Repository Interaction: Calls IAICustomerKeyRepository.GetAIKeyListAsync() (AIAssistant.usp_ApiCredential_Manage ActionId 6).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKeyItemResult.</returns>
        public async Task<ResultArgs> GetAIKeyListAsync(AIKeyQueryDTO query)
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
                    result.ResultData = await repository.GetAIKeyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.GetKeyListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Encrypts and saves the client key of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Key button of the AI Keys page.
        /// Request Flow: AICustomerKeyController.SaveAICustomerKey() -> AICustomerKeyService.SaveAICustomerKeyAsync() -> IAIKeyEncryptionService.Encrypt() -> IAICustomerKeyRepository.AddAICustomerKeyAsync().
        /// Validation Details: AICustomerApiKeyDTOValidator ran before the action (key required, 8 to 500 characters, no whitespace or control characters, label at most 100); the request must carry a user.
        /// Business Logic: Without a valid master key the key is refused with 500 "The encryption key is not configured." before anything is encrypted or stored. Otherwise the trimmed key is encrypted
        /// (AES-256-GCM, a new nonce each time) and only the cipher text, the master key id and the last four characters go to the repository; the label defaults to "Client key". The procedure adds the key,
        /// replaces ONLY the account's previous active client key of the SAME provider (its keys of other providers stay active, so a customer can hold a Gemini key and a Grok key at once; the replaced key is kept Disabled as history)
        /// and sets the account's KeyMode to 2 in one transaction: an unknown account (-1) answers NotFound, a provider that is not active (-2) answers BadRequest, a refused model (-3) UnprocessableEntity and a refused limit (-4) BadRequest. The new model codes (NewModelCodes, trimmed and de-duplicated here, validated before the action) are created by the procedure in the same transaction as active Medium models of the provider and linked to the key with ModelIds; an existing code is reused. The result data is the saved key id (Id) and the key it replaced (ReplacedKeyId, null when none).
        /// Repository Interaction: Calls IAICustomerKeyRepository.AddAICustomerKeyAsync() (AIAssistant.usp_CustomerKey_Add, which calls usp_ApiCredential_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the saved key id with the replaced key id (AICustomerApiKeySaveResult: Id, ReplacedKeyId); UnAuthorized; NotFound; BadRequest; InternalServerError (logged, with no key in the log or the message).
        /// </remarks>
        /// <param name="input">The account, provider, label and the plain key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAICustomerKeyAsync(AICustomerApiKeyDTO input)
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
                else if (!encryption.IsConfigured)
                {
                    AppLogger.LogWarning(logger, null, AICustomerKeyLogMessages.MasterKeyMissing, userContext.UserId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = AICustomerKeyMessages.EncryptionKeyNotConfigured;
                }
                else
                {
                    string apiKey = input.ApiKey.Trim();
                    var store = new AICustomerApiKeyStoreDTO
                    {
                        AccountId = input.AccountId,
                        ProviderId = input.ProviderId,
                        Label = ConversionHelper.LimitText(input.Label, AICustomerApiKeyLimits.LabelMaxLength) ?? AICustomerApiKeyLimits.DefaultLabel,
                        TokenLimit = input.TokenLimit is > 0 ? input.TokenLimit : null,
                        LimitPeriod = input.TokenLimit is > 0 ? input.LimitPeriod ?? AIKeyLimits.PeriodTotal : null,
                        ModelIds = input.ModelIds,
                        NewModelCodes = ConversionHelper.ToTrimmedDistinctTexts(input.NewModelCodes),
                        CipherText = encryption.Encrypt(apiKey, new AIKeyBinding { AccountId = input.AccountId, ProviderId = input.ProviderId }),
                        MasterKeyId = encryption.MasterKeyId,
                        Last4 = apiKey[Math.Max(0, apiKey.Length - AICustomerApiKeyLimits.Last4Length)..]
                    };
                    var saved = await repository.AddAICustomerKeyAsync(store);
                    (result.StatusCode, result.StatusMessage) = saved.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AICustomerApiKeyOutcome.ProviderInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.ProviderInvalid),
                        AICustomerApiKeyOutcome.ModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey),
                        AICustomerApiKeyOutcome.LimitInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid),
                        _ => (ErrorCodes.NotFound, AICustomerKeyMessages.AccountNotFound)
                    };
                    result.ResultData = saved.Id > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.SaveKeyFailed, input.AccountId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Encrypts and saves a platform key.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Platform Key button of the AI Keys page: a key OptionC buys, shared by customers, kept encrypted in the database like a client key (no secret in user secrets any more).
        /// Request Flow: AICustomerKeyController.AddAIPlatformKey() -> AICustomerKeyService.AddAIPlatformKeyAsync() -> IAIKeyEncryptionService.Encrypt() -> IAICustomerKeyRepository.AddAIPlatformKeyAsync().
        /// Validation Details: AIPlatformKeyDTOValidator ran before the action (provider positive, label required and at most 100, key 8 to 512 characters with no whitespace or control character); the request must carry a user.
        /// Business Logic: Without a valid master key the key is refused with 500 "The encryption key is not configured." before anything is encrypted or stored. Otherwise the trimmed key is encrypted (AES-256-GCM, a new
        /// nonce each time, the cipher text bound to its provider and master key id: platform|ProviderId|MasterKeyId) and only the cipher text, the master key id and the last four characters go to the repository. A provider
        /// that is not active (-1) answers BadRequest; a label the provider already has among its platform keys (-2) answers Conflict; the new model codes are handled as in SaveAICustomerKeyAsync. The plain key is never logged, returned or put in an exception message.
        /// Repository Interaction: Calls IAICustomerKeyRepository.AddAIPlatformKeyAsync() (AIAssistant.usp_ApiCredential_Manage ActionId 7).
        /// Response Details: Created with "Saved successfully." and the new key id; UnAuthorized; BadRequest; Conflict; InternalServerError (logged, with no key in the log or the message).
        /// </remarks>
        /// <param name="input">The provider, label and the plain key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAIPlatformKeyAsync(AIPlatformKeyDTO input)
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
                else if (!encryption.IsConfigured)
                {
                    AppLogger.LogWarning(logger, null, AICustomerKeyLogMessages.PlatformMasterKeyMissing, userContext.UserId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = AICustomerKeyMessages.EncryptionKeyNotConfigured;
                }
                else
                {
                    string apiKey = input.ApiKey.Trim();
                    var store = new AIPlatformKeyStoreDTO
                    {
                        ProviderId = input.ProviderId,
                        Label = ConversionHelper.LimitText(input.Label, AIPlatformKeyLimits.LabelMaxLength) ?? string.Empty,
                        TokenLimit = input.TokenLimit is > 0 ? input.TokenLimit : null,
                        LimitPeriod = input.TokenLimit is > 0 ? input.LimitPeriod ?? AIKeyLimits.PeriodTotal : null,
                        ModelIds = input.ModelIds,
                        NewModelCodes = ConversionHelper.ToTrimmedDistinctTexts(input.NewModelCodes),
                        CipherText = encryption.Encrypt(apiKey, new AIKeyBinding { ProviderId = input.ProviderId, IsPlatform = true }),
                        MasterKeyId = encryption.MasterKeyId,
                        Last4 = apiKey[Math.Max(0, apiKey.Length - AICustomerApiKeyLimits.Last4Length)..]
                    };
                    var saved = await repository.AddAIPlatformKeyAsync(store);
                    (result.StatusCode, result.StatusMessage) = saved.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AIPlatformKeyOutcome.LabelExists => (ErrorCodes.Conflict, AICustomerKeyMessages.PlatformKeyLabelExists),
                        AIPlatformKeyOutcome.ModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey),
                        AIPlatformKeyOutcome.LimitInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid),
                        _ => (ErrorCodes.BadRequest, AICustomerKeyMessages.ProviderInvalid)
                    };
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.SavePlatformKeyFailed, input.ProviderId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Enables or disables a key as the signed-in staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable and Disable buttons of the AI Keys page.
        /// Request Flow: AICustomerKeyController.UpdateAIKeyStatus() -> AICustomerKeyService.UpdateAIKeyStatusAsync() -> IAICustomerKeyRepository.UpdateAIKeyStatusAsync().
        /// Validation Details: AIKeyStatusDTOValidator ran before the action (key id positive, status 1 Active or 3 Disabled); the request must carry a user.
        /// Business Logic: Defence in depth: the service refuses any status other than Active or Disabled again (an Invalid status is set only by a connection test) before it reaches the database. A staff
        /// change is not a connection test, so the procedure stamps no validation time; enabling a client key disables the account's other client keys; the key is never deleted and the signed-in staff
        /// user is the updater. A key that does not exist (no row changed) answers NotFound.
        /// Repository Interaction: Calls IAICustomerKeyRepository.UpdateAIKeyStatusAsync() (AIAssistant.usp_ApiCredential_Manage ActionId 2 with IsTest = 0).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The key and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIKeyStatusAsync(AIKeyStatusDTO input)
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
                else if (input.Status is not (AIKeyStatus.Active or AIKeyStatus.Disabled))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AICustomerKeyMessages.StatusInvalid;
                }
                else
                {
                    var updated = await repository.UpdateAIKeyStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, AICustomerKeyMessages.KeyNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.UpdateKeyStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Edits a key as the signed-in staff user: its label, optionally its key value, its token limit and its models.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit Key form of the AI Keys page and of the Keys table of AI Customers. The provider, the customer account and the kind of key (platform or client) never change.
        /// Request Flow: AICustomerKeyController.UpdateAIKey() -> AICustomerKeyService.UpdateAIKeyAsync() -> IAICustomerKeyRepository.GetAIKeyEditTargetAsync() -> IAIKeyEncryptionService.Encrypt() (only with a new key) -> IAICustomerKeyRepository.UpdateAIKeyAsync().
        /// Validation Details: AIKeyUpdateDTOValidator ran before the action (key id positive, label at most 100, a key value 8 to 512 characters with no whitespace or control character, limit 0 to 1,000,000,000,000, period 1 or 2, at most 50 distinct positive model ids, at most 20 new model codes that are valid and distinct, and at most 50 models in all); the request must carry a user.
        /// Business Logic: The key's header (owner, provider, kind) is read first (no such key answers NotFound); the kind decides the rules the validator cannot know. A null label keeps the stored one; a blank label is refused with BadRequest for a platform key
        /// and becomes the default label "Client key" for a client key, as when it is added. A key value that is null or blank keeps the stored key; otherwise a client key must be at most 500 characters (BadRequest "too long"; a platform key may take 512), and without a valid master key
        /// the key is refused with 500 "The encryption key is not configured." before anything is encrypted. The trimmed key is encrypted (AES-256-GCM, a new nonce each time) with the SAME binding the add uses: a client key to its account, provider and master key id, a platform key to its provider and master key id, so
        /// the cipher text of an own key can never be written to another customer's key; only the cipher text, the master key id and the last four characters go to the repository, the plain key is never logged, returned or put in an exception message. A limit of null or 0 removes the
        /// limit (the key then never blocks); a limit above 0 without a period counts as Total; the limit and the models are a full replacement. Each new model code is trimmed, de-duplicated and created by the procedure in the same transaction as an active Medium model of the key's provider
        /// (an existing code of the provider is reused), then linked to the key with ModelIds. A replaced key value clears the validation time, turns an Invalid key Active again and leaves a Disabled key Disabled (all in the procedure, one transaction).
        /// Repository Interaction: Calls IAICustomerKeyRepository.GetAIKeyEditTargetAsync() (AIAssistant.usp_ApiCredential_Manage ActionId 9) and IAICustomerKeyRepository.UpdateAIKeyAsync() (ActionId 8): 1 done, 0 no such key (NotFound), -2 a platform key of the provider has the label (Conflict),
        /// -3 a model is invalid (UnprocessableEntity), -4 the limit is invalid (BadRequest), -5 the label is blank (BadRequest), -6 the key value is incomplete (BadRequest).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; BadRequest; Conflict; UnprocessableEntity; InternalServerError (logged, with no key in the log or the message).
        /// </remarks>
        /// <param name="input">The key, its label and optional new key value, its token limit and period, the model ids and the optional new model codes.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIKeyAsync(AIKeyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string? apiKey = string.IsNullOrWhiteSpace(input.ApiKey) ? null : input.ApiKey.Trim();
                var target = userContext.UserId > 0 ? await repository.GetAIKeyEditTargetAsync(input.Id) : null;
                bool isPlatform = target?.Source == AIKeyStatus.PlatformSource;
                string? label = input.Label is null ? null : ConversionHelper.LimitText(input.Label, AICustomerApiKeyLimits.LabelMaxLength);
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (target is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AICustomerKeyMessages.KeyNotFound;
                }
                else if (input.Label is not null && label is null && isPlatform)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AICustomerKeyMessages.PlatformKeyLabelRequired;
                }
                else if (apiKey is not null && !isPlatform && apiKey.Length > AICustomerApiKeyLimits.ApiKeyMaxLength)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AICustomerKeyMessages.ApiKeyTooLong;
                }
                else if (apiKey is not null && !encryption.IsConfigured)
                {
                    AppLogger.LogWarning(logger, null, AICustomerKeyLogMessages.KeyEditMasterKeyMissing, userContext.UserId);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = AICustomerKeyMessages.EncryptionKeyNotConfigured;
                }
                else
                {
                    var store = new AIKeyUpdateStoreDTO
                    {
                        Id = input.Id,
                        Label = input.Label is null ? null : label ?? AICustomerApiKeyLimits.DefaultLabel,
                        TokenLimit = input.TokenLimit is > 0 ? input.TokenLimit : null,
                        LimitPeriod = input.TokenLimit is > 0 ? input.LimitPeriod ?? AIKeyLimits.PeriodTotal : null,
                        ModelIds = input.ModelIds,
                        NewModelCodes = ConversionHelper.ToTrimmedDistinctTexts(input.NewModelCodes),
                        CipherText = apiKey is null ? null : encryption.Encrypt(apiKey, isPlatform ? new AIKeyBinding { ProviderId = target.ProviderId, IsPlatform = true } : new AIKeyBinding { AccountId = target.AccountId.GetValueOrDefault(), ProviderId = target.ProviderId }),
                        MasterKeyId = apiKey is null ? null : encryption.MasterKeyId,
                        Last4 = apiKey?[Math.Max(0, apiKey.Length - AICustomerApiKeyLimits.Last4Length)..]
                    };
                    var updated = await repository.UpdateAIKeyAsync(store);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIKeyUpdateOutcome.LabelExists => (ErrorCodes.Conflict, AICustomerKeyMessages.PlatformKeyLabelExists),
                        AIKeyUpdateOutcome.ModelInvalid => (ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey),
                        AIKeyUpdateOutcome.LimitInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid),
                        AIKeyUpdateOutcome.LabelInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.PlatformKeyLabelRequired),
                        AIKeyUpdateOutcome.KeyInvalid => (ErrorCodes.BadRequest, AICustomerKeyMessages.ApiKeyRequired),
                        _ => (ErrorCodes.NotFound, AICustomerKeyMessages.KeyNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerKeyLogMessages.UpdateKeyFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }
        #endregion PUT Methods
    }
}
