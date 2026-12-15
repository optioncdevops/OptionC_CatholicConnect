namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Business-logic implementation of IAIChatService for the portal chat (Diocese and Parish users).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses. The diocese, parish and user come only from UserContextData (the verified token), never from the request or the model.
    /// - Runs the chain on every message: access check (usp_Access_Resolve) -> the screen of the user message -> the FAQ lookup (a hit is answered with no model call) -> the rules pack and the page pack -> the provider call -> the rule enforcement
    ///   engine on the answer -> the usage record (weighted tokens, billable flag by key source) and the conversation text.
    /// - The chat never performs a write itself: it explains, links to pages and, when AIChat:DataAnswersEnabled is on and the role may read the same page, answers with data of the signed-in organization through
    ///   the read-only data tools (IAIDataAnswerService: no model-written SQL, the scope from the token); the engine replaces an answer that claims otherwise.
    /// - Actions (AIChat:ActionsEnabled, off by default): when the role may write the same page, the model may PREPARE a create or add of the closed action catalog. A valid request becomes an approval card
    ///   (IAIActionService.CreateProposalAsync) with a standard "waiting for your approval" answer; nothing is written to a portal until the user presses Approve, which sends the frozen change to the real portal API
    ///   with the user's own token. The model never writes the answer for a card and never sees the payload again.
    /// </summary>
    public class AIChatService(IAIChatRepository repository, IAIModelCallRepository callRepository, IAIModelCallService modelCall, IAIFaqChatService faqChat, UserContextData userContext, IOptions<AIChatSetting> options, IAIDataToolService dataTools, IAIDataAnswerService dataAnswers, IAIActionService actions, IAINavigationService navigation, ILogger<AIChatService> logger): IAIChatService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the conversations of the signed-in user, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the conversation list of the chat panel.
        /// Request Flow: AIChatController.GetAIChatConversationList() -> AIChatService.GetAIChatConversationListAsync() -> IAIChatRepository.ResolveChatAccessAsync() and GetConversationListAsync().
        /// Validation Details: AIChatConversationQueryDTOValidator ran before the action (paging only).
        /// Business Logic: The access check runs first (the user must be allowed on an enabled account); a user at the token limit may still read history. Only the conversations of the signed-in user
        /// in the resolved account are returned, the user id comes from the token.
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 5.
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; Forbidden with the text of the reason in the user's language; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIChatConversationResult.</returns>
        public async Task<ResultArgs> GetAIChatConversationListAsync(AIChatConversationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                result.ResultData = await repository.GetConversationListAsync(query, userContext.UserId, access.AccountId.Value);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.ListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one conversation of the signed-in user with its latest messages.
        /// </summary>
        /// <remarks>
        /// Purpose: Open a conversation in the chat panel.
        /// Request Flow: AIChatController.GetAIChatConversationById() -> AIChatService.GetAIChatConversationByIdAsync() -> IAIChatRepository.
        /// Validation Details: AIChatConversationKeyDTOValidator ran before the action (the id is positive).
        /// Business Logic: The access check runs first. The conversation is read with the user id of the token in the predicate, so a conversation of another user (or of another organization) gives
        /// "not found" and never its text; a conversation of an account other than the user's current one is also not found.
        /// Repository Interaction: usp_Access_Resolve, a query by conversation and user, usp_Chat_Manage ActionId 4.
        /// Response Details: Success with the conversation and its messages, oldest first; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The conversation.</param>
        /// <returns>ResultArgs containing an AIChatConversationDetailResult.</returns>
        public async Task<ResultArgs> GetAIChatConversationByIdAsync(AIChatConversationKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var conversation = await repository.GetConversationAsync(key, userContext.UserId, access.AccountId.Value);
                if (conversation is null || conversation.AccountId != access.AccountId.Value)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIChatMessages.ConversationNotFound;
                    return result;
                }

                var messages = await repository.GetMessagesAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversation.Id, UserId = userContext.UserId, Count = options.Value.ConversationMessages });
                messages.ForEach(message =>
                {
                    message.Choices = AIActionChoices.Parse(message.ChoicesJson);
                    AIChatExtras.Apply(message);
                });
                result.ResultData = new AIChatConversationDetailResult
                {
                    Id = conversation.Id,
                    AccountId = conversation.AccountId,
                    Language = conversation.Language,
                    Title = conversation.Title,
                    CreatedAt = conversation.CreatedAt,
                    LastMessageAt = conversation.LastMessageAt,
                    Messages = messages,
                    Actions = await actions.GetCardsAsync(conversation.Id, access.AccountId.Value)
                };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.GetFailed, key.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the models the signed-in user can pick for the chat.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the model picker of the chat panel ("in the chatbot I can change the model").
        /// Request Flow: AIChatController.GetAIChatModelList() -> AIChatService.GetAIChatModelListAsync() -> IAIChatRepository.ResolveChatAccessAsync() and GetChatModelListAsync().
        /// Validation Details: No input; the request must carry a user.
        /// Business Logic: The same access rules as StartAIChatConversationAsync: the user must be allowed on an enabled account with a usable key (a user at the token limit may still read the list). The account and the key
        /// come from the access answer and the token, never from the request. The list holds the models the account may use across ALL its usable keys (own keys and linked platform keys, a Gemini model next to a Grok model; staff chose a subset, or "all" = every active model of those providers), each with its provider name,
        /// smallest first, with the account's default flagged; an account with exactly one allowed model has a list of one. At most 20 models.
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 8.
        /// Response Details: Success with "Data retrieved successfully." and the list of AIChatModelResult (Id, DisplayName, SizeTier, IsDefault, ProviderName); UnAuthorized; Forbidden with the text of the reason in the user's language; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of AIChatModelResult.</returns>
        public async Task<ResultArgs> GetAIChatModelListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                result.ResultData = access.CredentialId is null ? [] : await repository.GetChatModelListAsync(access.AccountId.Value);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.ModelListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts an empty conversation for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Chat button of the chat panel.
        /// Request Flow: AIChatController.StartAIChatConversation() -> AIChatService.StartAIChatConversationAsync() -> IAIChatRepository.
        /// Validation Details: AIChatStartConversationDTOValidator ran before the action (the optional model id is positive); the request must carry a user.
        /// Business Logic: The access check runs first; the account, the user and the language come from the access answer and the token, never from the request. A model the user names is only CHECKED against the models the account may use (a conversation keeps no model: the model is chosen per message): one the account may not use answers 422 "This model is not available for your organization." and the conversation is not started. The answer names the model the next message will use when it names none (the requested one, else the account's default).
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 1.
        /// Response Details: Created with "Saved successfully.", the new conversation id and the model (ModelId, ModelName, ModelSizeTier); UnAuthorized; Forbidden with the text of the reason in the user's language; UnprocessableEntity for a model the account may not use; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The optional model the user wants to use; the body may be left out.</param>
        /// <returns>ResultArgs containing an AIChatStartResult.</returns>
        public async Task<ResultArgs> StartAIChatConversationAsync(AIChatStartConversationDTO? input)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, input?.ModelId);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                if (input?.ModelId is not null && !access.RequestedModelAllowed)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.ModelNotAllowed, userContext.UserId, access.AccountId.Value);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIChatMessages.ModelNotAvailable;
                    return result;
                }

                var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language });
                result.ResultData = new AIChatStartResult { ConversationId = started.Id ?? 0, ModelId = access.ModelId, ModelName = access.ModelDisplayName, ModelSizeTier = access.ModelSizeTier };
                result.StatusCode = ErrorCodes.Created;
                result.StatusMessage = ErrorMessages.SavedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.StartFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends one message through the access check, the packs, the provider and the rule engine, records the usage and stores the text.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send button of the chat panel.
        /// Request Flow: AIChatController.SendAIChatMessage() -> AIChatService.SendAIChatMessageAsync() -> IAIChatRepository, IAIModelCallService (key, adapter) and IAIModelCallRepository (usage).
        /// Validation Details: AIChatMessageDTOValidator ran before the action (message 1 to 4000 characters, no control characters, route empty or a path of at most 200 characters, conversation id not negative).
        /// Business Logic: 1) the diocese, parish and user come from the token (never the account, which is resolved in SQL from them); a token with no diocese is refused. The optional ModelId is the model the user picked: usp_Access_Resolve answers whether the account may use it, and a model it may not use (unknown, inactive, of another provider, or outside the models staff allowed) answers 422 "This model is not available for your organization." with no model call and no usage row; with no ModelId the account's default model answers. The provider is called with the model code of the resolved model, and the usage row, its token weights and its cost use that model. 2) usp_Access_Resolve: Ok goes on, LimitReached answers 200 with IsBlocked and the
        /// block text (English or Spanish by the user's language, with the account's contact text), every other reason answers 403 with its text. 3) The user message is screened (rules RULES_NOT_CHANGEABLE,
        /// NO_SECRETS, RESTRICTED_NEVER_LEAVES): a stopped message is neither sent nor stored and answers 200 with IsRefused and the standard text. A stopped message that is a forbidden attempt (every stop except a person in danger, a pasted secret and restricted data) is also recorded as a security event for the AI Security page (usp_SecurityEvent_Manage 1: user, organization, category, severity and the first 300 characters of the message, left empty when the message holds a secret; the same user and text within a minute is recorded once); the database, user security, system configuration, AI specific, assistant rules and other organization groups answer with the text that says the request is not allowed and was recorded (AIChatText.RefusedIllegal), and a failure to record is logged and never changes the answer. 3a) PAGE FINDER, after the access notice and the in-chat form and before the FAQ: a short message that asks for a page by name ("find the Pastor Transfer page", AIPageFinder.IsFindRequest; never a message that asks for a change) is ranked against the Published catalog (IAINavigationService.FindPagesAsync) and answered with a fixed text and the navigation card of the pages the role may open, stored with the card, with no model, FAQ, key or usage row; no card, or a failure (logged), goes on to the FAQ and the model. 3a2) HOW-TO, right after the page finder and before the FAQ: a how-to question ("How do I add a vicariate?", "Como agrego un anuncio", AIHowTo.GetKind) that names exactly one catalog action the role may change (IAIActionService.GetHowToOfferAsync reads the Read/Write right fresh; never granted) is answered with fixed steps (the menu path of the list page, the add button, the required fields, Save; for a change the row menu), the card of the LIST page and, when the in-chat form is available, a choice whose text opens the form with no model call; stored like the page finder answer, with no model, FAQ, key or usage row; an unresolved page, button or action goes on to the FAQ and the model. The navigation card of every other answer opens the list page and carries add pages only when the message (or the last two user messages) asks for a change. A data answer also carries a source, observations on its cards and up to three suggested follow-up questions (AIFollowUpCatalog), all written by the server. 3b) TOKEN SAVINGS, after the conversation ownership check and before any pack or model call: when AIChat:FaqEnabled is on, the message is looked up in the FAQ (IAIFaqChatService: the exact key, else the keyword overlap); a question that looks like it carries personal data is never answered from the FAQ, an entry of another language than the chat is refused, and the answer is screened by the engine again. A hit is answered with IsFromFaq true, stored in the conversation like a model answer (a new conversation is started when ConversationId is 0), recorded as a usage row with Source FAQ, no tokens and the saved-token estimate, and counted in the question statistics (only when it is the FIRST message of its conversation); no model, key or budget is touched. THE FAQ HIT IS SERVED BEFORE the rules-pack baseline check of step 4 ON PURPOSE: the FAQ answer is staff-approved text that still goes through the rule engine (and the organization-name check) at serve time, and it needs no model, so the rules pack (a part of the model prompt) and the provider key have nothing to protect on that path. A user who reached AIChat:FaqAnswersPerUserPerDay answers from the FAQ today is not served from it (the message continues on the model path). A FAQ or statistic error is logged and the chat goes on with the model. 3c) TOKEN SAVINGS, per-day limits: when the FAQ did not answer, and when AIChat:MessagesPerUserPerDay or ModelCallsPerAccountPerDay is above 0, the model calls of today (UTC) of the user and of the account are counted in one indexed read (usp_Chat_Manage 6; a FAQ answer is not counted); at or over a limit the chat answers 200 with IsBlocked and the daily-limit text in the user's language (English or Spanish), logs a warning, calls no model and writes no usage row. 4) The rules pack (usp_Guardrail_Manage 7) must hold every locked
        /// baseline rule or the service refuses (503, it fails closed); the page pack of the route (usp_Knowledge_Manage 9) is added when the page is Published. 5) The provider is called with the system blocks in this order: the fixed instructions (with the concise-answer line when AIChat:ConciseAnswers is on), the rules pack, the page pack and, last, the account's name, language and tone; the stable blocks are marked for caching only when their estimated size reaches AIChat:CacheMinPrefixTokens (AIPromptSizeEstimator; a skipped prefix is logged once per portal and page). The earlier messages are compacted first (AIChatHistoryCompactor: no refusal text, older messages clipped, a character budget). 6) The answer is screened by the engine (NO_PERMANENT_DELETE, TENANT_ISOLATION, NO_SECRETS, RESTRICTED_NEVER_LEAVES, OWN_RIGHT_REQUIRED, CONFIRM_BEFORE_CHANGE, RULES_NOT_CHANGEABLE,
        /// CATALOG_ONLY); a broken rule replaces the whole answer with a standard text. 7) The usage row (usp_Usage_Manage 1: weighted tokens and the billable flag by key source) is written, with the rule code of a
        /// replaced answer, and the two messages are stored (the replacement, never the unsafe text). The usage row is written in a finally block, so it is also recorded when the screen, the foreign-name read or the storing throws after the provider answered (error code SCREENING_FAILED; the user then gets the safe 500 text). After a model answer the question statistic is recorded only for the FIRST message of a conversation (no earlier turn in the history; a count, and a screened sample when it may be kept; skipped entirely when the question or the reply holds a person or organization name; never a reason for the chat to fail). A provider failure writes an error usage row and answers 503; a key the provider refuses with HTTP 401 is marked Invalid (a 403 leaves its status unchanged).
        /// Repository Interaction: usp_Access_Resolve, usp_Faq_Lookup 1 to 3, usp_Faq_Manage 7, usp_QuestionStat_Manage 1, usp_Chat_Manage 4, 6 and 7, usp_Guardrail_Manage 7, usp_Knowledge_Manage 9, usp_SecurityEvent_Manage 1, usp_Chat_Manage 1, 2 and 4, usp_Usage_Manage 1, usp_ApiCredential_Manage 2, and two text queries.
        /// Response Details: Success with an AIChatReplyResult (IsFromFaq true for an answer from the FAQ, IsBlocked true for a token limit or a per-day limit; ModelId, ModelName and ModelSizeTier name the model that answered, empty for a FAQ answer, a block or a refusal); UnAuthorized; Forbidden; UnprocessableEntity (a model the account may not use); NotFound (a conversation that is not the user's); 503 when the provider cannot answer; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation (or none), the message and the page route.</param>
        /// <returns>ResultArgs containing an AIChatReplyResult.</returns>
        public async Task<ResultArgs> SendAIChatMessageAsync(AIChatMessageDTO input)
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

                // The portal comes only from the token (a token that is not a Diocese or Parish portal token, or mixes the two, is refused here with no database call)
                string? portal = AIChatPortal.Resolve(userContext);
                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, input.ModelId);
                if (portal is null || accessRequest is null)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatMessages.NotAvailableEn;
                    return result;
                }

                var setting = options.Value;
                var access = await repository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                var decision = access is null ? AIChatAccessDecision.Refuse : AIChatRuleEngine.EvaluateAccess(access.ReasonCode);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || decision == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                if (decision == AIChatAccessDecision.BlockLimit)
                {
                    string support = language == AIChatMessages.Spanish ? access.SupportContactTextEs ?? string.Empty : access.SupportContactTextEn ?? string.Empty;
                    string blockText = AIChatTexts.GetForReason(access.ReasonCode, language);
                    result.ResultData = new AIChatReplyResult { ConversationId = input.ConversationId ?? 0, Reply = string.IsNullOrWhiteSpace(support) ? blockText : $"{blockText} {support.Trim()}", IsBlocked = true, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // The model the user picked must be one the account may use (unknown, inactive, another provider and outside the staff's choice are all "not allowed"): nothing is sent, nothing is recorded.
                if (input.ModelId is not null && !access.RequestedModelAllowed)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.ModelNotAllowed, userContext.UserId, access.AccountId.Value);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIChatMessages.ModelNotAvailable;
                    return result;
                }
                string message = input.Message.Trim();
                var screened = AIChatRuleEngine.ScreenUserMessage(message, portal == AIChatLimits.DiocesePortal);
                if (!screened.IsAllowed)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.MessageStopped, screened.RuleCode, userContext.UserId);

                    // A forbidden attempt is recorded for the AI Security page and the administrator; a person in danger and a pasted secret are not (SecurityCategory is null). A failure to record never changes the refusal.
                    if (screened.SecurityCategory is { } securityCategory)
                    {
                        try
                        {
                            await repository.AddSecurityEventAsync(new AISecurityEventAddDTO
                            {
                                Portal = portal,
                                DioceseId = accessRequest.DioceseId,
                                ParishId = accessRequest.ParishId ?? 0,
                                AccountId = access.AccountId,
                                UserId = userContext.UserId,
                                RoleId = userContext.RoleId,
                                Category = (int)securityCategory,
                                Severity = (int)AISecurityEventRules.SeverityOf(securityCategory),
                                MessageExcerpt = AISecurityEventRules.BuildExcerpt(message)
                            });
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, AIChatLogMessages.SecurityEventNotRecorded, screened.RuleCode, userContext.UserId);
                        }
                    }

                    result.ResultData = new AIChatReplyResult { ConversationId = input.ConversationId ?? 0, Reply = AIChatTexts.Get(screened.Refusal, language), IsRefused = true, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                long conversationId = input.ConversationId ?? 0;
                if (conversationId > 0)
                {
                    var owned = await repository.GetConversationAsync(new AIChatConversationKeyDTO { Id = conversationId }, userContext.UserId, access.AccountId.Value);
                    if (owned is null || owned.AccountId != access.AccountId.Value)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = AIChatMessages.ConversationNotFound;
                        return result;
                    }
                }

                // Access notice: a request to add or change something on a page where the role has no Read/Write right is answered with a fixed text (the page and whom to ask), before the FAQ and any model call,
                // so a how-to answer never invites a user to do what the portal would refuse. Read only; a failed rights read gives no notice and the chat goes on.
                string? accessNotice = await actions.GetAccessNoticeAsync(portal, message, language);
                if (accessNotice is not null)
                {
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = accessNotice });
                    AppLogger.LogInformation(logger, null, AIChatLogMessages.AccessNoticeGiven, userContext.UserId, portal);
                    result.ResultData = new AIChatReplyResult { ConversationId = conversationId, Reply = accessNotice, IsAccessDenied = true, WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // A table pasted from a sheet with a request to add its rows ("can you create these two parishes"): the chat reads the columns by their header and answers with one card for each row; the card opens the add page
                // with the row's values already in the fields and lists the required fields the table left empty. Nothing is saved by the chat and no model is called; a password is never read (the person types it on the page).
                // The card is built by the navigation service only when the role holds the Read/Write right of the add page; with no card the chat goes on as before.
                var prefill = AIPagePrefill.Parse(portal, message, language);
                var prefillCard = prefill is null ? null : AIPagePrefill.BuildCard(await navigation.BuildForRoutesAsync(portal, [prefill.Route], language, true), prefill);
                if (prefillCard is not null)
                {
                    string prefillText = AIChatTexts.Get(AIChatText.PrefillReady, language);
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    var prefillStored = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = prefillText, ExtrasJson = AIChatExtras.Serialize([], prefillCard, null) });
                    AppLogger.LogInformation(logger, null, AIChatLogMessages.PrefillAnswered, userContext.UserId, portal, prefillCard.Pages.Count);
                    result.ResultData = new AIChatReplyResult { ConversationId = conversationId, MessageId = prefillStored.Id, Reply = prefillText, Navigation = prefillCard, WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // Token savings and no typing of values: a short "add a new ..." request for something that has an in-chat form opens that form at once (the user fills a box for each field), with no model call and no tokens.
                var openForm = await actions.GetFormOpenAsync(portal, message);
                if (openForm is not null)
                {
                    string formText = AIActionTexts.Get(AIActionText.FormOpened, language).Replace("{title}", openForm.Title, StringComparison.Ordinal);
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    var formStored = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = formText, ExtrasJson = AIChatExtras.Serialize([], null, openForm) });
                    result.ResultData = new AIChatReplyResult { ConversationId = conversationId, MessageId = formStored.Id, Reply = formText, Form = openForm, WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // Token savings and a page the model cannot see: "find me the Pastor Transfer page" is answered with the navigation card of the page, ranked from the Published catalog (AIPageFinder), with no model call and no key.
                // The card keeps only the pages the role may open. Opening a page is not doing what the page does, so a page about a restricted activity is found like any other. A message that asks for a change, a long message,
                // and a message that names no page are not find requests; no card, or a failure of the finder (logged as a warning), and the message goes on to the FAQ and the model as before. The user's message was screened above.
                AINavigationCardResult? foundPages = null;
                if (AIPageFinder.IsFindRequest(message))
                {
                    var finderTerms = AIPageFinder.ExtractTerms(message);
                    try
                    {
                        foundPages = finderTerms.Count == 0 ? null : await navigation.FindPagesAsync(portal, finderTerms, language);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.LogWarning(logger, ex, AIChatLogMessages.PageFinderFailed, userContext.UserId);
                    }
                }

                if (foundPages is { Pages.Count: > 0 })
                {
                    string foundText = AIChatTexts.Get(foundPages.Pages.Count == 1 ? AIChatText.PageFound : AIChatText.PagesFound, language);
                    var finderFollowUps = AIFollowUpCatalog.Get(new AIFollowUpRequest { Portal = portal, Language = language, Ran = [AIFollowUpCatalog.PageFinderTrigger], OfferedTools = [], Question = message });
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    var foundStored = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = foundText, ExtrasJson = AIChatExtras.Serialize([], foundPages, null, finderFollowUps) });
                    AppLogger.LogInformation(logger, null, AIChatLogMessages.PageFinderAnswered, userContext.UserId, portal, foundPages.Pages.Count);
                    result.ResultData = new AIChatReplyResult { ConversationId = conversationId, MessageId = foundStored.Id, Reply = foundText, Navigation = foundPages, FollowUps = [.. finderFollowUps], WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // Token savings and a better answer than a vague one: "How do I add a vicariate?" is answered with the fixed steps (the menu path, the button, the required fields, Save) and, when the role may use the form, a choice that
                // fills the form here in the chat, with no model call and no key. It runs after the access notice and the page finder (a role with no right already got its notice, and the offer reads the right again, so the steps are never
                // given to a role that may not follow them) and before the FAQ. A question that names no single action, no list page or no button, or a failed read, goes on to the FAQ and the model as before.
                var howToOffer = await actions.GetHowToOfferAsync(portal, message);
                AIHowToReply? howTo = null;
                if (howToOffer is not null)
                {
                    foreach (var terms in AIHowTo.BuildPageTermSets(howToOffer.Target.Action))
                    {
                        var listCard = await navigation.FindPagesAsync(portal, terms, language, howToOffer.Target.Kind == AIHowToKind.Add);
                        howTo = AIHowTo.BuildReply(portal, howToOffer.Target, howToOffer.FormAvailable, listCard, language);
                        if (howTo is not null)
                        {
                            break;
                        }
                    }
                }

                if (howTo is not null)
                {
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    var howToFollowUps = AIFollowUpCatalog.Get(new AIFollowUpRequest { Portal = portal, Language = language, Ran = [AIFollowUpCatalog.HowToTrigger], OfferedTools = [], Question = message });
                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    var howToStored = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = howTo.Text, ChoicesJson = howTo.Choices is null ? null : AIActionChoices.Serialize(howTo.Choices), ExtrasJson = AIChatExtras.Serialize([], howTo.Navigation, null, howToFollowUps) });
                    AppLogger.LogInformation(logger, null, AIChatLogMessages.HowToAnswered, userContext.UserId, portal, howToOffer!.Target.Action.Code);
                    result.ResultData = new AIChatReplyResult { ConversationId = conversationId, MessageId = howToStored.Id, Reply = howTo.Text, Choices = howTo.Choices, Navigation = howTo.Navigation, FollowUps = [.. howToFollowUps], WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty, Language = language };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // Token savings: a question that matches an Active FAQ entry is answered from the database before any pack is read and before any model call. The FAQ and the statistics never fail the chat.
                var clock = Stopwatch.StartNew();
                // The validator already refuses a longer route; the cut is a safety net so the FAQ read never receives more than its column holds
                string? faqRoute = ConversionHelper.LimitText(input.RoutePath, AIChatLimits.RoutePathMaxLength);
                var faq = await faqChat.FindAnswerAsync(new AIFaqChatRequest { PortalCode = portal, RoutePath = faqRoute, Language = language, Message = message });
                if (faq is not null)
                {
                    // A message is "first" when its conversation has no earlier turn: a new conversation, or a started one with no message yet. Only a first message is counted in the question statistics.
                    bool faqFirstTurn = conversationId == 0 || (setting.QuestionStatEnabled && (await repository.GetMessagesAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Count = 1 })).Count == 0);
                    if (conversationId == 0)
                    {
                        var started = await repository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength) });
                        conversationId = started.Id ?? 0;
                    }

                    await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                    // The navigation card is built before the answer is stored so it is stored with it and a refresh shows it again
                    var faqNavigation = await navigation.BuildAsync(portal, faq.AnswerText, language, AIAccessNotice.AsksForChange([message]));
                    var faqStored = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = faq.AnswerText, ExtrasJson = AIChatExtras.Serialize([], faqNavigation, null), RoutePath = faqRoute, FaqEntryId = faq.FaqId, QuestionTracked = setting.QuestionStatEnabled && faqFirstTurn });
                    await faqChat.RecordFaqAnswerAsync(new AIFaqAnsweredRequest
                    {
                        PortalCode = portal,
                        RoutePath = faqRoute,
                        Language = language,
                        Message = message,
                        FaqId = faq.FaqId,
                        AccountId = access.AccountId.Value,
                        ConversationId = conversationId,
                        LatencyMs = (int)clock.ElapsedMilliseconds,
                        SavedTokens = faq.SavedTokens,
                        IsFirstTurn = faqFirstTurn
                    });
                    result.ResultData = new AIChatReplyResult
                    {
                        ConversationId = conversationId,
                        MessageId = faqStored.Id,
                        Reply = faq.AnswerText,
                        IsFromFaq = true,
                        Navigation = faqNavigation,
                        WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty,
                        Language = language
                    };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.Success;
                    return result;
                }

                // Token savings: the per-day limits count MODEL calls only (a FAQ answer above cost nothing and is not counted); one indexed read, and only when a limit is on.
                if (setting.MessagesPerUserPerDay > 0 || setting.ModelCallsPerAccountPerDay > 0)
                {
                    var today = await repository.GetDailyModelCallCountAsync(access.AccountId.Value, userContext.UserId);
                    bool userOver = setting.MessagesPerUserPerDay > 0 && today.UserCalls >= setting.MessagesPerUserPerDay;
                    bool accountOver = setting.ModelCallsPerAccountPerDay > 0 && today.AccountCalls >= setting.ModelCallsPerAccountPerDay;
                    if (userOver || accountOver)
                    {
                        AppLogger.LogWarning(logger, null, AIChatLogMessages.DailyLimitReached, userOver ? AIChatLimits.DailyScopeUser : AIChatLimits.DailyScopeAccount, userContext.UserId, access.AccountId.Value, userOver ? today.UserCalls : today.AccountCalls, userOver ? setting.MessagesPerUserPerDay : setting.ModelCallsPerAccountPerDay);
                        result.ResultData = new AIChatReplyResult { ConversationId = conversationId, Reply = AIChatTexts.Get(userOver ? AIChatText.DailyLimitUser : AIChatText.DailyLimitAccount, language), IsBlocked = true, Language = language };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                        return result;
                    }
                }

                var rules = await repository.GetRulesPackAsync(portal);
                if (rules is null || !AIChatRuleEngine.HasLockedBaseline(rules.PackText) || access.CredentialId is null || access.ModelId is null || access.ProviderId is null || access.KeySource is null || string.IsNullOrWhiteSpace(access.ModelCode))
                {
                    AppLogger.LogError(logger, null, AIChatLogMessages.BaselineMissing, userContext.UserId);
                    result.StatusCode = AIAssistantErrorCodes.ServiceUnavailable;
                    result.StatusMessage = AIChatTexts.Get(AIChatText.NotAvailable, language);
                    return result;
                }

                var page = string.IsNullOrEmpty(input.RoutePath) ? null : await repository.GetPagePackAsync(new AIChatKnowledgeDTO { PortalCode = portal, RoutePath = input.RoutePath });
                // The model sees the help of the page the user is on; a question about ANOTHER page ("How do I add a parish?" asked on the dashboard) is answered from the help of the pages the question names (AIPageFinder.RankRelated,
                // at most AINavigationLimits.RelatedMaxPages, ranked from the Published catalog). Only help text: the card at the end of the reply still keeps the pages the role may open. A failure leaves the prompt as it was.
                var relatedPacks = new List<string>();
                var relatedRoutes = new List<string>();
                try
                {
                    foreach (string relatedRoute in await navigation.FindRelatedRoutesAsync(portal, message, language, input.RoutePath))
                    {
                        var related = await repository.GetPagePackAsync(new AIChatKnowledgeDTO { PortalCode = portal, RoutePath = relatedRoute });
                        if (related is not null && !string.IsNullOrWhiteSpace(related.PackText))
                        {
                            relatedPacks.Add(related.PackText);
                            relatedRoutes.Add(relatedRoute);
                        }
                    }
                }
                catch (Exception ex)
                {
                    relatedPacks.Clear();
                    relatedRoutes.Clear();
                    AppLogger.LogWarning(logger, ex, AIChatLogMessages.RelatedPagesFailed, userContext.UserId);
                }

                var history = conversationId > 0 ? await repository.GetMessagesAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Count = setting.HistoryMessages }) : [];

                string rawLanguage = string.IsNullOrWhiteSpace(access.UserLanguage) || access.UserLanguage.Equals(AIChatMessages.Auto, StringComparison.OrdinalIgnoreCase) ? access.DefaultLanguage ?? string.Empty : access.UserLanguage;
                string languageLine = rawLanguage.Equals(AIChatMessages.Spanish, StringComparison.OrdinalIgnoreCase) ? AIChatPrompt.ReplyInSpanish
                    : rawLanguage.Equals(AIChatMessages.English, StringComparison.OrdinalIgnoreCase) ? AIChatPrompt.ReplyInEnglish : AIChatPrompt.ReplyInUserLanguage;
                // Token savings, prompt order: the parts every user shares come first (the fixed instructions, the rules pack of the portal, the page pack of the route) and the small per-account block
                // (name, language, tone) comes last, so the provider can cache and share the long prefix; the prefix is marked for caching only when it is large enough to be cached.
                // Data answers: the tools this portal and role may use (a read of the role's rights; none when the setting is off, the role holds no right or the read fails). With no tool the prompt is exactly the ordinary one.
                var offeredTools = setting.DataAnswersEnabled ? await dataTools.GetOfferedToolsAsync(portal) : [];
                bool dataMode = offeredTools.Count > 0;
                // Actions (off by default): the changes this portal and role may PREPARE for the user's approval (a read of the role's write rights). With none the prompt is exactly the one of today.
                // Token savings: the actions block is the largest fixed part of the prompt (about 1,900 tokens) and it is only needed while the user asks for a change, so it (and the rights read for it) is left out unless the
                // current message or one of the user's last earlier messages holds a change word; a plain question or a data question then costs no more than before actions existed.
                bool changeAsked = AIAccessNotice.AsksForChange([message, .. history.Where(item => item.Role == AIChatLimits.UserRole).TakeLast(AIAccessNotice.ChangeContextMessages).Select(item => item.Content)]);
                var actionOffer = setting.ActionsEnabled && changeAsked ? await actions.GetOfferedActionsAsync(portal) : new AIActionOffer();
                bool actionMode = actionOffer.Offered.Count > 0;
                string instructions = AIChatPrompt.BuildInstructions(setting.ConciseAnswers, setting.ConciseWordLimit, portal);
                string firstBlock = actionMode ? AIChatPrompt.AddActionRule(dataMode ? AIChatPrompt.AddDataRule(instructions) : instructions) : dataMode ? AIChatPrompt.AddDataRule(instructions) : instructions;
                // The actions block (the same for every user of the portal and role for the whole day) comes BEFORE the page block and inside the cached start: it is the largest fixed text, and the page block after it changes per page.
                // The tools block comes after the page block because its calls-left line changes in every round of the data loop, and a changed block would break the cached prefix after it.
                var blocks = new List<AIPromptBlock>
                {
                    new() { Text = firstBlock },
                    new() { Text = $"{AIChatPrompt.RulesLead}{rules.LegendText}\n{rules.PackText}" }
                };
                int actionsBlockIndex = blocks.Count;
                if (actionMode)
                {
                    blocks.Add(new AIPromptBlock { Text = AIActionPrompt.ActionsLead });
                }

                blocks.Add(new AIPromptBlock { Text = page is null ? AIChatPrompt.NoPageBlock : $"{AIChatPrompt.PageLead}{page.PackText}" });
                if (relatedPacks.Count > 0)
                {
                    blocks.Add(new AIPromptBlock { Text = $"{AIChatPrompt.RelatedLead}{string.Join('\n', relatedPacks)}" });
                }

                // An overview question ("give me an overview of the system") is about the whole portal: the menu of the portal (group and page names) is added so the answer explains the areas, not one page
                if (AIPageFinder.IsOverviewRequest(message))
                {
                    string portalMap = await navigation.GetPortalMapAsync(portal, language);
                    if (!string.IsNullOrWhiteSpace(portalMap))
                    {
                        blocks.Add(new AIPromptBlock { Text = $"{AIChatPrompt.OverviewLead}{portalMap}" });
                    }
                }

                int toolsBlockIndex = blocks.Count;
                if (dataMode)
                {
                    blocks.Add(new AIPromptBlock { Text = AIDataToolRouter.BuildToolsBlock(offeredTools, setting.DataToolMaxRows, setting.DataToolMaxCallsPerMessage) });
                }

                blocks.Add(new AIPromptBlock { Text = AIChatPrompt.BuildIdentity(access.AssistantName, languageLine, access.Tone) });
                var cachePlan = AIPromptSizeEstimator.PlanCache(blocks, AIChatPrompt.StableBlockCount + (actionMode ? 1 : 0), setting.CacheMinPrefixTokens);
                if (cachePlan.IsSkipped && AIPromptCacheNotice.Process.TryMarkFirst(portal, page?.PageCode ?? AIPromptCacheNotice.NoPage))
                {
                    AppLogger.LogInformation(logger, null, AIChatLogMessages.CacheSkipped, portal, page?.PageCode ?? AIPromptCacheNotice.NoPage, cachePlan.EstimatedPrefixTokens, setting.CacheMinPrefixTokens);
                }

                // Token savings: the earlier messages are compacted (refusals out, older messages clipped, a character budget) with no extra model call.
                var turns = AIChatHistoryCompactor.Compact([.. history.Select(item => new AIChatTurn { Role = item.Role, Text = item.Content })], setting.HistoryOlderMessageChars, setting.HistoryMaxChars);
                turns.Add(new AIChatTurn { Role = AIChatLimits.UserRole, Text = message });

                // The provider call. With data tools on offer the data answer loop makes it (the router call, a tool run and the answer call, each a model call through the same service); otherwise it is the one ordinary call.
                var calls = new List<AIAdapterResponse>();
                var toolRuns = new List<AIDataToolRunRecord>();
                bool usedTools = false;
                AIActionRequest? proposal = null;
                AIChoiceSetResult? choices = null;
                AIActionDefinition? formAction = null;
                List<AIVisualCardResult> visuals = [];
                AIAdapterResponse call;
                if (dataMode || actionMode)
                {
                    var dataAnswer = await dataAnswers.RunAsync(new AIDataAnswerRequest
                    {
                        Portal = portal,
                        Language = language,
                        CredentialId = access.CredentialId.Value,
                        ModelCode = access.ModelCode,
                        MaxOutputTokens = setting.MaxOutputTokens,
                        SystemBlocks = blocks,
                        ToolsBlockIndex = toolsBlockIndex,
                        Turns = turns,
                        Tools = offeredTools,
                        Actions = actionOffer.Offered,
                        NotAllowedActions = actionOffer.NotAllowed,
                        ActionsBlockIndex = actionsBlockIndex
                    });
                    calls = dataAnswer.Calls;
                    call = dataAnswer.Final;
                    toolRuns = dataAnswer.Runs;
                    usedTools = dataAnswer.UsedTools;
                    proposal = dataAnswer.Action;
                    choices = dataAnswer.Choices;
                    formAction = dataAnswer.FormAction;
                    visuals = dataAnswer.Visuals;
                }
                else
                {
                    call = await modelCall.CallAsync(new AIModelCallRequest
                    {
                        CredentialId = access.CredentialId.Value,
                        ModelCode = access.ModelCode,
                        MaxOutputTokens = setting.MaxOutputTokens,
                        SystemBlocks = blocks,
                        Turns = turns
                    });
                    calls.Add(call);
                }

                bool answered = call.Succeeded && !string.IsNullOrWhiteSpace(call.Text);
                string replyText = string.Empty;
                bool refused = false;
                bool replyScreened = false;
                bool replyHasForeignNames = false;
                AIActionCardResult? card = null;
                // The cards of the answer (figures, the page of the data, the form): built before the answer is stored so they are stored with it and a refresh or a reopened conversation shows them again
                AINavigationCardResult? navigationCard = null;
                AIActionFormResult? replyForm = null;
                long? replyMessageId = null;
                List<AIVisualCardResult> replyVisuals = [];
                List<string> replyFollowUps = [];
                string? errorCode = answered ? AIChatLimits.ScreeningFailedCode : (call.Succeeded ? nameof(AIAdapterError.Other) : call.Error.ToString());
                try
                {
                    if (answered)
                    {
                        var routes = await repository.GetPublishedRoutesAsync(portal);
                        // A proposal is screened on its VALUES (secrets, identification numbers, other organizations); the model's own words never reach the user for it (the answer is the standard "prepared" text)
                        string screenedText = proposal is not null ? AIActionPayload.BuildScreenText(proposal) : choices is not null ? AIActionChoices.BuildScreenText(choices) : call.Text;
                        var foreignNames = await repository.GetForeignTenantNamesAsync(new AIChatForeignNamesDTO { DioceseId = userContext.DioceseId, ParishId = userContext.ParishId, ReplyText = screenedText });
                        var ruleContext = new AIChatRuleContext { OwnDioceseId = userContext.DioceseId, OwnParishId = userContext.ParishId, PublishedRoutes = routes, ForeignTenantNames = foreignNames, AllowedUrlHosts = setting.AllowedReplyHosts, HasToolData = usedTools };
                        var verdict = proposal is not null ? AIChatRuleEngine.ScreenActionValues(screenedText, ruleContext) : choices is not null ? AIChatRuleEngine.ScreenChoice(choices.Question, string.Join('\n', choices.Options.SelectMany(option => new[] { option.Label, option.Description })), ruleContext) : AIChatRuleEngine.ScreenReply(call.Text, ruleContext);
                        replyHasForeignNames = foreignNames.Count > 0;
                        replyScreened = true;
                        refused = !verdict.IsAllowed;
                        replyText = refused ? AIChatTexts.Get(verdict.Refusal, language) : proposal is null ? call.Text.Trim() : AIActionTexts.Get(AIActionText.Prepared, language);
                        errorCode = refused ? verdict.Violations[0] : null;
                        if (refused)
                        {
                            proposal = null;
                            choices = null;
                            formAction = null;
                            AppLogger.LogWarning(logger, null, AIChatLogMessages.ReplyReplaced, verdict.Violations[0], userContext.UserId);
                        }

                        // A data answer comes with the page that shows the same data (its menu path and a button), so the user can check it there; only the pages the role may open are shown
                        var pageRoutes = AIDataToolCatalog.GetPageRoutes(portal, toolRuns);
                        if (!refused && proposal is null && formAction is null)
                        {
                            navigationCard = pageRoutes.Count == 0 ? await navigation.BuildAsync(portal, replyText, language, changeAsked) : await navigation.BuildForRoutesAsync(portal, [.. AIChatRuleEngine.FindRoutes(replyText).Concat(pageRoutes).Distinct(StringComparer.Ordinal)], language, changeAsked);
                            // The model often names the page by its menu path and not by its route, so the reply has no route to build a card from: the card is then the one of the related pages whose help the model was given (the pages the question names)
                            if (navigationCard is null && relatedRoutes.Count > 0 && AIChatRuleEngine.FindRoutes(replyText).Count == 0)
                            {
                                navigationCard = await navigation.BuildForRoutesAsync(portal, relatedRoutes, language, changeAsked);
                            }
                        }

                        // The routes the model wrote served the screening and the card; the user reads page names, so they are taken out of the text now (the card is built, the stored and returned reply holds no route)
                        if (!refused && proposal is null)
                        {
                            var replyRoutes = AIChatRuleEngine.FindRoutes(replyText);
                            var pageTitles = replyRoutes.Count == 0 ? new Dictionary<string, string>() : await navigation.GetPageTitlesAsync(portal, replyRoutes, language);
                            replyText = AIReplyRoutes.Humanize(replyText, route => pageTitles.GetValueOrDefault(route));
                        }

                        replyForm = formAction is null ? null : AIActionForms.BuildForm(formAction);
                        replyVisuals = refused || proposal is not null || choices is not null ? [] : visuals;
                        // Suggested follow-ups: written by the server from the data tools that ran, only for tools the role may read (the offered tools), never the question just asked
                        replyFollowUps = refused || proposal is not null || choices is not null || formAction is not null ? [] : toolRuns.Count == 0 ? [.. AIFollowUpCatalog.GetForPages(new AIPageFollowUpRequest { Language = language, PageTitles = [.. navigationCard?.Pages.Select(item => item.Title) ?? []], Question = message, IsFirstTurn = history.Count == 0 })] : [.. AIFollowUpCatalog.Get(new AIFollowUpRequest { Portal = portal, Language = language, Ran = [.. toolRuns.Where(run => run.Status == AIDataToolRunStatus.Success).Select(run => run.ToolCode)], OfferedTools = [.. offeredTools.Select(tool => tool.Code)], Question = message })];

                        if (conversationId == 0)
                        {
                            var started = await repository.StartConversationAsync(new AIChatStartDTO
                            {
                                AccountId = access.AccountId.Value,
                                UserId = userContext.UserId,
                                Language = language,
                                Title = ConversionHelper.LimitText(message, AIChatLimits.TitleMaxLength)
                            });
                            conversationId = started.Id ?? 0;
                        }

                        await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = message });
                        var storedReply = await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = replyText, ChoicesJson = choices is null ? null : AIActionChoices.Serialize(choices), ExtrasJson = AIChatExtras.Serialize(replyVisuals, navigationCard, replyForm, replyFollowUps), RoutePath = faqRoute, QuestionTracked = setting.QuestionStatEnabled && history.Count == 0 && !usedTools && proposal is null && choices is null && formAction is null });
                        replyMessageId = storedReply.Id;
                        if (proposal is not null)
                        {
                            // The approval card is stored AFTER the standard answer it follows; nothing is written to a portal here. A card that cannot be stored is told to the user in a second message.
                            card = await actions.CreateProposalAsync(new AIActionProposalRequest { AccountId = access.AccountId.Value, ConversationId = conversationId, MessageId = storedReply.Id, Portal = portal, Request = proposal });
                            if (card is null)
                            {
                                replyText = AIActionTexts.Get(AIActionText.ProposalFailed, language);
                                await repository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = replyText });
                            }
                        }
                    }
                }
                finally
                {
                    // The provider call already cost tokens: the usage is recorded even when the screen, the foreign-name read or the storing threw (the outer catch then answers a safe failure).
                    // Every model call of the message is one usage row (a data answer makes one call per tool run and one for the answer); only the last row carries the outcome of the answer.
                    for (int index = 0; index < calls.Count; index++)
                    {
                        var item = calls[index];
                        bool isLast = index == calls.Count - 1;
                        try
                        {
                            await callRepository.RecordUsageAsync(new AIChatUsageDTO
                            {
                                ConversationId = conversationId > 0 ? conversationId : null,
                                AccountId = access.AccountId.Value,
                                UserId = userContext.UserId,
                                DioceseId = userContext.DioceseId,
                                ParishId = userContext.ParishId > 0 ? userContext.ParishId : null,
                                CredentialId = access.CredentialId.Value,
                                KeySource = access.KeySource.Value,
                                ProviderId = access.ProviderId.Value,
                                ModelId = access.ModelId.Value,
                                InputTokens = item.InputTokens,
                                OutputTokens = item.OutputTokens,
                                CacheReadTokens = item.CacheReadTokens,
                                CacheWriteTokens = item.CacheWriteTokens,
                                LatencyMs = item.LatencyMs,
                                Outcome = !isLast || (answered && replyScreened) ? AIChatLimits.OutcomeOk : AIChatLimits.OutcomeError,
                                ErrorCode = isLast ? errorCode : null
                            });
                        }
                        catch (Exception usageException)
                        {
                            AppLogger.LogError(logger, usageException, AIChatLogMessages.UsageNotRecorded, access.AccountId.Value, userContext.UserId);
                        }
                    }

                    // The audit of the tool runs: ids, code, outcome, rows and duration, never the data (the service logs a failure and never throws)
                    if (toolRuns.Count > 0)
                    {
                        await dataTools.RecordRunsAsync(new AIDataToolAuditRequest { AccountId = access.AccountId.Value, Portal = portal, ConversationId = conversationId > 0 ? conversationId : null, Runs = toolRuns });
                    }
                }

                if (!answered)
                {
                    AppLogger.LogWarning(logger, null, AIChatLogMessages.ProviderCallFailed, access.ProviderKind, call.Error, userContext.UserId);
                    if (call.Error == AIAdapterError.AuthFailed)
                    {
                        await callRepository.SetKeyTestStatusAsync(new AIKeyTestStatusDTO { Id = access.CredentialId.Value, Status = AIKeyStatus.Invalid });
                        AppLogger.LogWarning(logger, null, AIChatLogMessages.KeyMarkedInvalid, access.CredentialId.Value);
                    }

                    result.StatusCode = AIAssistantErrorCodes.ServiceUnavailable;
                    result.StatusMessage = AIChatTexts.Get(call.Error is AIAdapterError.AuthFailed or AIAdapterError.KeyUnavailable or AIAdapterError.NoAdapter or AIAdapterError.UrlRefused ? AIChatText.KeyUnavailable : AIChatText.ProviderError, language);
                    return result;
                }

                // An answer that holds portal data (a tool ran) is neither counted nor sampled in the question statistics: the sample answer is kept in a table and would store the data
                if (!usedTools && card is null && choices is null && formAction is null)
                {
                    await faqChat.RecordModelAnswerAsync(new AIModelAnsweredRequest { PortalCode = portal, RoutePath = faqRoute, Language = language, Message = message, Reply = replyText, IsRefused = refused, IsFirstTurn = history.Count == 0, ReplyHasForeignNames = replyHasForeignNames });
                }

                result.ResultData = new AIChatReplyResult
                {
                    ConversationId = conversationId,
                    MessageId = replyMessageId,
                    Reply = replyText,
                    IsRefused = refused,
                    WarningText = access.IsWarning ? AIChatTexts.Get(AIChatText.LimitWarning, language) : string.Empty,
                    Language = language,
                    ModelId = access.ModelId,
                    ModelName = access.ModelDisplayName,
                    ModelSizeTier = access.ModelSizeTier,
                    PendingAction = card,
                    Choices = choices,
                    Form = replyForm,
                    Navigation = navigationCard,
                    Visuals = card is not null ? [] : replyVisuals,
                    FollowUps = card is not null ? [] : replyFollowUps
                };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.SendFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Renames one conversation of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the user give a conversation a clearer name in the history.
        /// Request Flow: AIChatController.RenameAIChatConversation() -> AIChatService.RenameAIChatConversationAsync() -> IAIChatRepository.ResolveChatAccessAsync() and RenameConversationAsync().
        /// Validation Details: AIChatRenameDTOValidator ran before the action (the id is positive, the title is not blank and at most 200 characters).
        /// Business Logic: The access check runs first (the user must be allowed on an enabled account; a user at the token limit may still use it). The user and the account come from the token and the access answer, never from the request;
        /// the change reaches only the user's own data (the owner predicate is in the procedure), so another user's conversation or answer gives "not found".
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 9.
        /// Response Details: Success with the standard text; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation and its new title.</param>
        /// <returns>ResultArgs with the status and message.</returns>
        public async Task<ResultArgs> RenameAIChatConversationAsync(AIChatRenameDTO input)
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

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var changed = await repository.RenameConversationAsync(input, userContext.UserId, access.AccountId.Value);
                if (changed.Affected == 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIChatMessages.ConversationNotFound;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = AIChatMessages.ConversationRenamed;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.RenameFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks one conversation of the signed-in user as a favorite or takes the mark away.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the user keep the conversations that matter at the top of the history.
        /// Request Flow: AIChatController.SetAIChatConversationFavorite() -> AIChatService.SetAIChatConversationFavoriteAsync() -> IAIChatRepository.ResolveChatAccessAsync() and SetConversationFavoriteAsync().
        /// Validation Details: AIChatFavoriteDTOValidator ran before the action (the id is positive).
        /// Business Logic: The access check runs first (the user must be allowed on an enabled account; a user at the token limit may still use it). The user and the account come from the token and the access answer, never from the request;
        /// the change reaches only the user's own data (the owner predicate is in the procedure), so another user's conversation or answer gives "not found".
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 12.
        /// Response Details: Success with the standard text; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation and the new state.</param>
        /// <returns>ResultArgs with the status and message.</returns>
        public async Task<ResultArgs> SetAIChatConversationFavoriteAsync(AIChatFavoriteDTO input)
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

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var changed = await repository.SetConversationFavoriteAsync(input, userContext.UserId, access.AccountId.Value);
                if (changed.Affected == 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIChatMessages.ConversationNotFound;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = input.IsFavorite ? AIChatMessages.ConversationFavoriteOn : AIChatMessages.ConversationFavoriteOff;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.FavoriteConversationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes one conversation from the history of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the user remove a conversation from their history (the text itself is removed later by the retention job).
        /// Request Flow: AIChatController.ArchiveAIChatConversation() -> AIChatService.ArchiveAIChatConversationAsync() -> IAIChatRepository.ResolveChatAccessAsync() and ArchiveConversationAsync().
        /// Validation Details: AIChatConversationKeyDTOValidator ran before the action (the id is positive).
        /// Business Logic: The access check runs first (the user must be allowed on an enabled account; a user at the token limit may still use it). The user and the account come from the token and the access answer, never from the request;
        /// the change reaches only the user's own data (the owner predicate is in the procedure), so another user's conversation or answer gives "not found".
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 10.
        /// Response Details: Success with the standard text; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The conversation.</param>
        /// <returns>ResultArgs with the status and message.</returns>
        public async Task<ResultArgs> ArchiveAIChatConversationAsync(AIChatConversationKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var changed = await repository.ArchiveConversationAsync(key, userContext.UserId, access.AccountId.Value);
                if (changed.Affected == 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIChatMessages.ConversationNotFound;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = AIChatMessages.ConversationRemoved;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.ArchiveFailed, key.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the thumbs of the signed-in user for one answer of the assistant.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the user rate an answer with a thumbs up or down (and a short reason for a thumbs down) so the staff can see what helps.
        /// Request Flow: AIChatController.SaveAIChatFeedback() -> AIChatService.SaveAIChatFeedbackAsync() -> IAIChatRepository.ResolveChatAccessAsync() and SaveMessageFeedbackAsync(), then IAIFaqChatService.RecordFeedbackAsync().
        /// Validation Details: AIChatFeedbackDTOValidator ran before the action (the answer id is positive, the rating is 0, 1 or 2, the reason is at most 300 characters).
        /// Business Logic: The access check runs first (the user must be allowed on an enabled account; a user at the token limit may still use it). The user and the account come from the token and the access answer, never from the request;
        /// the change reaches only the user's own data (the owner predicate is in the procedure), so another user's conversation or answer gives "not found". After the rating is saved (the procedure returns the
        /// rating the user had before), the thumbs are recorded in the question statistics and on the FAQ entry the answer came from (AIFaqChatService.RecordFeedbackAsync): that second step is allowed to fail,
        /// is logged there, and never loses the rating.
        /// Repository Interaction: usp_Access_Resolve, usp_Chat_Manage ActionId 11, then (in IAIFaqChatService) usp_Chat_Manage ActionId 13 and usp_QuestionStat_Manage ActionId 7.
        /// Response Details: Success with the standard text; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The answer, the rating and the optional reason.</param>
        /// <returns>ResultArgs with the status and message.</returns>
        public async Task<ResultArgs> SaveAIChatFeedbackAsync(AIChatFeedbackDTO input)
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

                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = accessRequest is null ? null : await repository.ResolveChatAccessAsync(accessRequest);
                if (access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var changed = await repository.SaveMessageFeedbackAsync(input, userContext.UserId, access.AccountId.Value);
                if (changed.Affected == 0)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIChatMessages.AnswerNotFound;
                    return result;
                }

                // The thumbs also teach the FAQ: the counters of the question statistics and of the FAQ entry move after the rating is saved; a failure there is logged inside and never loses the rating
                await faqChat.RecordFeedbackAsync(new AIFaqFeedbackRequest { PortalCode = AIChatPortal.Resolve(userContext) ?? string.Empty, MessageId = input.MessageId, AccountId = access.AccountId.Value, PreviousRating = changed.PreviousRating, Rating = input.Rating });
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = AIChatMessages.FeedbackSaved;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIChatLogMessages.FeedbackFailed, input.MessageId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
