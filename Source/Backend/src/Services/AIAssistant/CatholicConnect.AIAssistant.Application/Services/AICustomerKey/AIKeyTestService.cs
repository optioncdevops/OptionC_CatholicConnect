namespace CatholicConnect.AIAssistant.Application.Services.AICustomerKey
{
    /// <summary>
    /// Business-logic implementation of IAIKeyTestService: the connection test of one key and the test message of one AI customer, for Acutis staff.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses and takes the same provider path as the portal chat (IAIModelCallService: key read, decryption, adapter). The plain key is never logged, returned or stored;
    ///   the reply text of a test message is screened by the same rule engine as the chat. The staff user is the signed-in user of the token.
    /// </summary>
    public class AIKeyTestService(IAIModelCallRepository repository, IAIModelCallService modelCall, UserContextData userContext, IOptions<AIChatSetting> options, ILogger<AIKeyTestService> logger): IAIKeyTestService
    {
        #region POST Methods

        /// <summary>
        /// Tests one key with a minimal request and sets its status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Test Connection button of the AI Keys page.
        /// Request Flow: AICustomerKeyController.TestAIKey() -> AIKeyTestService.TestAIKeyAsync() -> IAIModelCallRepository (key, model) -> IAIModelCallService.CallAsync() -> the provider adapter.
        /// Validation Details: AIKeyTestDTOValidator ran before the action (key id positive); the staff right (feature 22 Read/Write) was checked before the action.
        /// Business Logic: The key is read with its provider; the default model of the provider that the key allows is chosen from the database (no model name is written in code); one call of a few tokens
        /// is sent whatever the key status (a staff test of a disabled key is allowed). The provider accepting it sets the key Active and stamps the validation time; the provider refusing it (HTTP 401)
        /// sets the key Invalid; every other failure (HTTP 403 included, which is not proof of an invalid key; busy, unreachable, no adapter, unreadable key, refused address, bad request) leaves the status as it is and says why. The key is never returned.
        /// Repository Interaction: usp_ApiCredential_Manage ActionId 4 and 2 (IsTest 1), QueryText.AIKeyTestModel.
        /// Response Details: Success with an AIKeyTestResult and "The connection test passed."; NotFound; UnprocessableEntity for a refusal that is the key's or the setup's, with the AIKeyTestResult in the body;
        /// 503 for a provider that is busy or unreachable; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The key.</param>
        /// <returns>ResultArgs containing an AIKeyTestResult.</returns>
        public async Task<ResultArgs> TestAIKeyAsync(AIKeyTestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var key = await repository.GetKeyForUseAsync(input.Id);
                if (key is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AICustomerKeyMessages.KeyNotFound;
                    return result;
                }

                var model = await repository.GetKeyTestModelAsync(key.Id, key.ProviderId);
                if (model is null)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIKeyTestMessages.NoModel;
                    return result;
                }

                var call = await modelCall.CallAsync(new AIModelCallRequest
                {
                    CredentialId = key.Id,
                    ModelCode = model.ModelCode,
                    MaxOutputTokens = options.Value.ConnectionTestMaxTokens,
                    IgnoreKeyStatus = true,
                    Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = AIKeyTestMessages.ConnectionTestText }]
                });

                int status = key.Status;
                if (call.Succeeded)
                {
                    status = AIKeyStatus.Active;
                    await repository.SetKeyTestStatusAsync(new AIKeyTestStatusDTO { Id = key.Id, Status = AIKeyStatus.Active, UpdatedBy = userContext.UserId });
                }
                else if (call.Error == AIAdapterError.AuthFailed)
                {
                    status = AIKeyStatus.Invalid;
                    await repository.SetKeyTestStatusAsync(new AIKeyTestStatusDTO { Id = key.Id, Status = AIKeyStatus.Invalid, UpdatedBy = userContext.UserId });
                }

                result.ResultData = new AIKeyTestResult
                {
                    KeyId = key.Id,
                    IsValid = call.Succeeded,
                    Status = status,
                    ErrorKind = call.Error.ToString(),
                    ModelCode = model.ModelCode,
                    InputTokens = call.InputTokens,
                    OutputTokens = call.OutputTokens
                };
                (result.StatusCode, result.StatusMessage) = call.Error switch
                {
                    AIAdapterError.None => (ErrorCodes.Success, AIKeyTestMessages.TestPassed),
                    AIAdapterError.AuthFailed => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.AuthFailed),
                    AIAdapterError.NoAdapter => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.NoAdapter),
                    AIAdapterError.KeyUnavailable => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.KeyUnavailable),
                    AIAdapterError.UrlRefused => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.UrlRefused),
                    AIAdapterError.BadRequest => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.BadRequest),
                    AIAdapterError.Forbidden => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.Forbidden),
                    AIAdapterError.RateLimited or AIAdapterError.Unavailable or AIAdapterError.Timeout => (AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable),
                    AIAdapterError.Other => (AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Other),
                    _ => (AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Other)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.KeyTestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends one short message through the access chain, the key and the provider of one AI customer and records the usage against its account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Test Message button of the AI Customers page (design section 17, point 5): Acutis staff are not members of any diocese or parish, so the chain runs for the account itself.
        /// Request Flow: AICustomerController.SendAICustomerTestMessage() -> AIKeyTestService.SendAICustomerTestMessageAsync() -> IAIModelCallRepository -> IAIModelCallService.CallAsync().
        /// Validation Details: AICustomerTestMessageDTOValidator ran before the action (account positive, message at most 500 characters); the staff right (feature 20 Read/Write) was checked before the action.
        /// Business Logic: usp_Access_ResolveAccount runs the access chain without a user check (account, key, model, key limits); any reason other than Ok is refused with a staff text (a used-up or missing budget
        /// is a real block). The call uses the same key, model and adapter as the chat, with a short system text. The usage is recorded against the account like a chat call (user 0 = a staff test, no conversation,
        /// weighted tokens debited, billable by key source), so a platform-key test spends the customer's tokens. The reply is screened by the same rule engine. A refused key is marked Invalid.
        /// Repository Interaction: usp_Access_ResolveAccount, usp_Usage_Manage ActionId 1, usp_ApiCredential_Manage ActionId 2.
        /// Response Details: Success with an AITestMessageResult (reply, model, the four token counts, weighted tokens); NotFound for an unknown customer; UnprocessableEntity for a customer that cannot be used or a
        /// provider refusal; 503 for a provider that is busy or unreachable; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The AI customer and the optional message.</param>
        /// <returns>ResultArgs containing an AITestMessageResult.</returns>
        public async Task<ResultArgs> SendAICustomerTestMessageAsync(AICustomerTestMessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var access = await repository.ResolveAccountAccessAsync(input.AccountId);
                if (access?.AccountId is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AICustomerKeyMessages.AccountNotFound;
                    return result;
                }

                if (access.ReasonCode != (int)AIAssistantReason.Ok)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = (AIAssistantReason)access.ReasonCode switch
                    {
                        AIAssistantReason.Disabled => AIKeyTestMessages.AccountDisabled,
                        AIAssistantReason.NoKey => AIKeyTestMessages.AccountNoKey,
                        AIAssistantReason.KeyInvalid => AIKeyTestMessages.AccountKeyInvalid,
                        AIAssistantReason.LimitReached => AIKeyTestMessages.AccountLimitReached,
                        AIAssistantReason.NoModel => AIKeyTestMessages.NoModel,
                        AIAssistantReason.Ok or AIAssistantReason.NoAccount or AIAssistantReason.UserNotAllowed => AIChatMessages.NotAvailableEn,
                        _ => AIChatMessages.NotAvailableEn
                    };
                    return result;
                }

                if (access.CredentialId is null || access.ModelId is null || access.ProviderId is null || access.KeySource is null || string.IsNullOrWhiteSpace(access.ModelCode))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIKeyTestMessages.AccountNoKey;
                    return result;
                }

                string text = ConversionHelper.LimitText(input.Message, AIChatLimits.MessageMaxLength) ?? AIKeyTestMessages.DefaultTestText;
                var call = await modelCall.CallAsync(new AIModelCallRequest
                {
                    CredentialId = access.CredentialId.Value,
                    ModelCode = access.ModelCode,
                    MaxOutputTokens = options.Value.TestMessageMaxTokens,
                    SystemBlocks = [new AIPromptBlock { Text = AIKeyTestMessages.TestSystemText }],
                    Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = text }]
                });

                var verdict = call.Succeeded ? AIChatRuleEngine.ScreenReply(call.Text, new AIChatRuleContext { OwnDioceseId = access.AccountDioceseId ?? 0, OwnParishId = access.AccountParishId ?? 0 }) : new AIChatReplyVerdict();
                long weighted = 0;
                long requestId = 0;
                try
                {
                    var saved = await repository.RecordUsageAsync(new AIChatUsageDTO
                    {
                        AccountId = access.AccountId.Value,
                        UserId = 0,
                        DioceseId = access.AccountDioceseId ?? 0,
                        ParishId = access.AccountParishId,
                        CredentialId = access.CredentialId.Value,
                        KeySource = access.KeySource.Value,
                        ProviderId = access.ProviderId.Value,
                        ModelId = access.ModelId.Value,
                        InputTokens = call.InputTokens,
                        OutputTokens = call.OutputTokens,
                        CacheReadTokens = call.CacheReadTokens,
                        CacheWriteTokens = call.CacheWriteTokens,
                        LatencyMs = call.LatencyMs,
                        Outcome = call.Succeeded ? AIChatLimits.OutcomeOk : AIChatLimits.OutcomeError,
                        ErrorCode = call.Succeeded ? null : call.Error.ToString()
                    });
                    weighted = saved?.WeightedTokens ?? 0;
                    requestId = saved?.RequestId ?? 0;
                }
                catch (Exception usageException)
                {
                    AppLogger.LogError(logger, usageException, AIChatLogMessages.UsageNotRecorded, access.AccountId.Value, userContext.UserId);
                }

                if (!call.Succeeded)
                {
                    if (call.Error == AIAdapterError.AuthFailed)
                    {
                        await repository.SetKeyTestStatusAsync(new AIKeyTestStatusDTO { Id = access.CredentialId.Value, Status = AIKeyStatus.Invalid, UpdatedBy = userContext.UserId });
                    }

                    (result.StatusCode, result.StatusMessage) = call.Error switch
                    {
                        AIAdapterError.AuthFailed => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.AuthFailed),
                        AIAdapterError.NoAdapter => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.NoAdapter),
                        AIAdapterError.KeyUnavailable => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.KeyUnavailable),
                        AIAdapterError.UrlRefused => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.UrlRefused),
                        AIAdapterError.BadRequest => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.BadRequest),
                        AIAdapterError.Forbidden => (ErrorCodes.UnprocessableEntity, AIKeyTestMessages.Forbidden),
                        AIAdapterError.None or AIAdapterError.RateLimited or AIAdapterError.Unavailable or AIAdapterError.Timeout or AIAdapterError.Other => (AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable),
                        _ => (AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable)
                    };
                    return result;
                }

                result.ResultData = new AITestMessageResult
                {
                    Reply = verdict.IsAllowed ? call.Text.Trim() : AIChatTexts.Get(verdict.Refusal, AIChatMessages.English),
                    ModelCode = access.ModelCode,
                    KeySource = access.KeySource.Value,
                    InputTokens = call.InputTokens,
                    OutputTokens = call.OutputTokens,
                    CacheReadTokens = call.CacheReadTokens,
                    CacheWriteTokens = call.CacheWriteTokens,
                    WeightedTokens = weighted,
                    RequestId = requestId,
                    LatencyMs = call.LatencyMs
                };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.TestMessageFailed, input.AccountId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
