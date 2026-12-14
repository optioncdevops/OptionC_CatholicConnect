namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Business-logic implementation of IAIActionService: the proposed changes of the portal chat.
    /// Service Responsibility:
    /// - The diocese, parish, user and role come only from UserContextData (the verified token); the model supplies only an action code and field values, validated against the closed catalog (AIActionCatalog).
    /// - Offers an action only when AIChat:ActionsEnabled is on, the portal API address is configured and the user's role holds the Read/Write right on the action's page (read fresh from the database); fails closed.
    /// - Stores a proposal as a frozen canonical payload with its hash. NOTHING is written to a portal by a proposal: only the user's Approve click on a card of their own does it.
    /// - Approve: the proposal must be the signed-in user's, on their account and portal, Pending and not expired; Pending to Executing is ONE conditional update (at most once; a double click or replay reports the stored
    ///   outcome and never sends twice); the hash and the catalog are checked again; then the change goes to the real portal API with the user's OWN bearer token, so the portal API stays the final authority. The portal's status
    ///   and message are shown unchanged. The token is never stored, logged or put in the payload.
    /// - Records the outcome in the proposal row (its audit) and as an assistant message of the conversation.
    /// </summary>
    public class AIActionService(IAIActionRepository repository, IAIChatRepository chatRepository, IAIPortalApiClient portalApi, UserContextData userContext, IOptions<AIChatSetting> options, IOptions<AIPortalApiSetting> portalOptions, TimeProvider timeProvider, ILogger<AIActionService> logger): IAIActionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the actions the signed-in user's role may make on the portal (and the ones it may not).
        /// </summary>
        /// <remarks>
        /// Purpose: Decide which actions the model is told about, so a role never sees an action it cannot make.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIActionService.GetOfferedActionsAsync() -> IAIActionRepository.GetActionWritableFeatureListAsync().
        /// Validation Details: The setting ActionsEnabled must be on, the portal API address configured, the portal diocese or parish and the token must carry a user, a role and a diocese (and a parish on the Parish portal).
        /// Business Logic: The features that open the actions of the portal are asked in one read; an action is offered when its feature is writable. A failed read offers nothing and is logged.
        /// Repository Interaction: AIAssistant.usp_Action_Rights.
        /// Response Details: The offer; empty for any of the above that fails.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The offer; empty when no action may be prepared.</returns>
        public async Task<AIActionOffer> GetOfferedActionsAsync(string portal)
        {
            var actions = AIActionCatalog.ForPortal(portal);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (!options.Value.ActionsEnabled || actions.Count == 0 || portalOptions.Value.GetBaseUri(portal) is null || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                return new AIActionOffer();
            }

            try
            {
                var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = string.Join(',', AIActionCatalog.FeatureIdsFor(portal))
                });
                var offered = AIActionCatalog.Offered(portal, writable);
                return offered.Count == 0 ? new AIActionOffer() : new AIActionOffer { Offered = offered, NotAllowed = [.. actions.Where(action => !offered.Contains(action))] };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.RightsFailed, userContext.UserId);
                return new AIActionOffer();
            }
        }

        /// <summary>
        /// Returns the access notice when the message asks to add or change something on a page where the signed-in user's role has no Read/Write right.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the user plainly, with no model call, that their role may not make the change and whom to ask for access.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIActionService.GetAccessNoticeAsync() -> IAIActionRepository.GetActionWritableFeatureListAsync().
        /// Validation Details: The token must carry a user, a role and a diocese (and a parish on the Parish portal); otherwise there is no notice.
        /// Business Logic: AIAccessNotice finds the pages the message asks to change (a change word and a noun of a catalog action, or, when the message names no catalog action, of the one clear page of AIPageAccessCatalog, a
        /// page the chat cannot change but can still name). Only when there is one, the Read/Write right of the role on those pages is read fresh; the pages without
        /// it are named in the notice. The rights are the same read as the offer (usp_Action_Rights), so the notice and the offer can never disagree. A failed read gives no notice and is logged: the chat goes on and the portal API
        /// still refuses what the role may not do. Independent of AIChat:ActionsEnabled: the notice is read only and writes nothing.
        /// Repository Interaction: AIAssistant.usp_Action_Rights (only for a message that asks for a change).
        /// Response Details: The text; null when none applies.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <param name="language">The chat language: en or es.</param>
        /// <returns>The notice text; null when none applies.</returns>
        public async Task<string?> GetAccessNoticeAsync(string portal, string message, string language)
        {
            var requested = AIAccessNotice.FindRequestedPages(portal, message);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (requested.Count == 0 || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                return null;
            }

            try
            {
                var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = string.Join(',', requested.Select(page => page.FeatureId))
                });
                var denied = requested.Where(page => !writable.Contains(page.FeatureId)).ToList();
                return denied.Count == 0 ? null : AIAccessNotice.BuildPagesText(portal, language, denied);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.RightsFailed, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Returns the in-chat form a short "add a new ..." message asks for, when the signed-in user's role may use it.
        /// </summary>
        /// <remarks>
        /// Purpose: The user says what they want ("add a new announcement") and the chat shows the form at once, with no model call and no tokens, so the user never has to find the form in the Forms menu.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIActionService.GetFormOpenAsync() -> IAIActionRepository.GetActionWritableFeatureListAsync().
        /// Validation Details: AIChat:ActionsEnabled on, the portal API address configured and a token with a user, a role and a diocese (and a parish on the Parish portal); otherwise there is no form.
        /// Business Logic: AIAccessNotice.FindFormAction reads the message (a short request to create, not a question, naming exactly one action with a form). Only then the Read/Write right of the role on its page is read fresh
        /// (the same read as the offer and the notice); without it there is no form (the access notice is given before this runs). A failed read gives no form and is logged: the chat goes on to the model.
        /// Repository Interaction: AIAssistant.usp_Action_Rights (only for a message that asks for a form).
        /// Response Details: The form; null when none applies.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The form; null when none applies.</returns>
        public async Task<AIActionFormResult?> GetFormOpenAsync(string portal, string message)
        {
            var action = AIAccessNotice.FindFormAction(portal, message);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (action is null || !options.Value.ActionsEnabled || portalOptions.Value.GetBaseUri(portal) is null || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                return null;
            }

            try
            {
                var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = action.FeatureId.ToString(CultureInfo.InvariantCulture)
                });
                return writable.Contains(action.FeatureId) ? AIActionForms.BuildForm(action) : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.RightsFailed, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Returns the action a how-to question is about, when the signed-in user's role may change its page.
        /// </summary>
        /// <remarks>
        /// Purpose: Answer "how do I add a vicariate?" with the fixed steps and the choice to fill the form in the chat, with no model call; never for a role that may not make the change.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIActionService.GetHowToOfferAsync() -> IAIActionRepository.GetActionWritableFeatureListAsync().
        /// Validation Details: The token must carry a user, a role and a diocese (and a parish on the Parish portal); otherwise there is no offer.
        /// Business Logic: AIHowTo.FindTarget reads the message (a how-to question that names exactly one catalog action and what it asks). Only then the Read/Write right of the role on the page of the action is read fresh (the same
        /// read as the offer, the notice and the form: usp_Action_Rights); without it there is no offer, so a role is never shown steps it may not follow (the access notice is given before this runs for a change word, and a
        /// question the notice does not judge, such as a conjugated Spanish verb, is stopped here). The steps do not depend on AIChat:ActionsEnabled; the in-chat form is offered only with the setting on and the portal API address
        /// configured. A failed read gives no offer and is logged: the chat goes on to the model.
        /// Repository Interaction: AIAssistant.usp_Action_Rights (only for a how-to question).
        /// Response Details: The offer; null when none applies.
        /// </remarks>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <param name="message">The user's message.</param>
        /// <returns>The offer; null when none applies.</returns>
        public async Task<AIHowToOffer?> GetHowToOfferAsync(string portal, string message)
        {
            var target = AIHowTo.FindTarget(portal, message);
            bool isParish = portal == AIChatLimits.ParishPortal;
            if (target is null || userContext.UserId <= 0 || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
            {
                return null;
            }

            try
            {
                var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = target.Action.FeatureId.ToString(CultureInfo.InvariantCulture)
                });
                return writable.Contains(target.Action.FeatureId) ? new AIHowToOffer { Target = target, FormAvailable = options.Value.ActionsEnabled && portalOptions.Value.GetBaseUri(portal) is not null } : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.RightsFailed, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Returns the approval cards of a conversation of the signed-in user, oldest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the pending and decided cards of a reopened conversation.
        /// Request Flow: AIChatService.GetAIChatConversationByIdAsync() -> AIActionService.GetCardsAsync() -> IAIActionRepository.GetPendingActionListAsync().
        /// Validation Details: The conversation was already checked as the user's; the procedure checks the owner again.
        /// Business Logic: Each card is built from the frozen payload and the catalog; a Pending card past its time reads as Expired. A failed read gives no cards and is logged (the conversation still opens).
        /// Repository Interaction: usp_PendingAction_Manage ActionId 7.
        /// Response Details: The cards.
        /// </remarks>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="accountId">The account the conversation belongs to.</param>
        /// <returns>The cards; empty when none or when the read fails.</returns>
        public async Task<List<AIActionCardResult>> GetCardsAsync(long conversationId, int accountId)
        {
            try
            {
                var rows = await repository.GetPendingActionListAsync(new AIPendingActionListDTO { ConversationId = conversationId, UserId = userContext.UserId, AccountId = accountId });
                return [.. rows.Select(AIActionPayload.BuildCard)];
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.CardsFailed, conversationId, userContext.UserId);
                return [];
            }
        }

        /// <summary>
        /// Returns the in-chat forms the signed-in user's role may fill in, and the ones it may not.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Forms menu of the chat; a role without the right sees the form named with the notice to ask for access, never a form it cannot submit.
        /// Request Flow: AIChatController.GetAIChatActionFormList() -> AIActionService.GetAIChatActionFormListAsync() -> IAIChatRepository (access), IAIActionRepository.GetActionWritableFeatureListAsync().
        /// Validation Details: None (no input); the portal, diocese, parish, user and role come from the token.
        /// Business Logic: 1) The access check runs first (as for a message). 2) The actions of the portal that have a form (single values only) are listed. 3) With AIChat:ActionsEnabled on and the portal API address configured, the
        /// Read/Write right of the role on their pages is read fresh in one call (usp_Action_Rights, the same read as the offer and the notice); the actions on a writable page become forms, the others are named as not allowed
        /// with the notice text. With the setting off, or a token that is incomplete, both lists are empty. A failed rights read gives empty lists and is logged: the chat never fails because of the forms.
        /// Repository Interaction: usp_Access_Resolve, AIAssistant.usp_Action_Rights.
        /// Response Details: Success with the AIActionFormListResult; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the form list.</returns>
        public async Task<ResultArgs> GetAIChatActionFormListAsync()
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

                string? portal = AIChatPortal.Resolve(userContext);
                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = portal is null || accessRequest is null ? null : await chatRepository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                if (portal is null || access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var list = new AIActionFormListResult();
                var withForm = AIActionCatalog.ForPortal(portal).Where(action => action.HasForm()).ToList();
                bool isParish = portal == AIChatLimits.ParishPortal;
                if (options.Value.ActionsEnabled && withForm.Count > 0 && portalOptions.Value.GetBaseUri(portal) is not null && userContext.RoleId > 0 && userContext.DioceseId > 0 && (!isParish || userContext.ParishId > 0))
                {
                    try
                    {
                        var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                        {
                            PortalCode = portal,
                            DioceseId = userContext.DioceseId,
                            ParishId = isParish ? userContext.ParishId : 0,
                            UserId = userContext.UserId,
                            RoleId = userContext.RoleId,
                            FeatureIds = string.Join(',', withForm.Select(action => action.FeatureId).Distinct())
                        });
                        list.Forms = [.. withForm.Where(action => writable.Contains(action.FeatureId)).Select(AIActionForms.BuildForm)];
                        var blocked = withForm.Where(action => !writable.Contains(action.FeatureId)).ToList();
                        list.NotAllowed = [.. blocked.Select(action => new AIActionFormBlockedResult { Code = action.Code, Title = action.Title, PageTitle = action.PageTitle })];
                        list.AccessNotice = blocked.Count == 0 ? string.Empty : AIAccessNotice.BuildText(portal, language, blocked);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.LogError(logger, ex, AIActionLogMessages.RightsFailed, userContext.UserId);
                        list = new AIActionFormListResult();
                    }
                }

                result.ResultData = list;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.FormListFailed, userContext.UserId);
                result.ResultData = null;
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks the values of an in-chat form and stores them as a Pending approval card of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Prepare button of an in-chat form: the same approval card as a change the assistant prepares from a message, with no model call and no token cost.
        /// Request Flow: AIChatController.PrepareAIChatAction() -> AIActionService.PrepareAIChatActionAsync() -> IAIChatRepository (access, conversation, screen, messages), IAIActionRepository (rights) and CreateProposalAsync().
        /// Validation Details: AIChatActionPrepareDTOValidator ran before the action (a code, at most 30 values, each at most 4000 characters). The portal, diocese, parish, user and role come from the token.
        /// Business Logic: 1) The access check runs first (as for a message); with the setting off or no portal API address the change is not available. 2) The action must be one of the portal that has a form. 3) The Read/Write
        /// right of the role on its page is read fresh; without it the answer is 403 with the notice to ask for access and nothing is stored. 4) The values are checked by AIActionRouter.Canonicalize, the same rule that checks a change
        /// the assistant prepares and that the approval checks again; a value that cannot be used is returned against its field, with no card (HTTP 200, so the form can show every field at once). 5) The values are screened as a
        /// proposal is (secrets, identification numbers and the names of other organizations); a refused form is returned as one error of the whole form. 6) The conversation is the user's own (a new one when none is given); two messages
        /// are stored (the form, with its title only, and the standard "prepared" answer) and the card is stored after them; nothing is written to a portal. A card that cannot be stored is told in a second message.
        /// Repository Interaction: usp_Access_Resolve, AIAssistant.usp_Action_Rights, usp_Chat_Manage 1, 2 and 4, usp_PendingAction_Manage ActionId 6 and 1.
        /// Response Details: Success with an AIActionPrepareResult (the card, or the errors); UnAuthorized; Forbidden; NotFound (a form that does not exist, or a conversation that is not the user's); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The conversation (or none), the action code and the values.</param>
        /// <returns>ResultArgs containing an AIActionPrepareResult.</returns>
        public async Task<ResultArgs> PrepareAIChatActionAsync(AIChatActionPrepareDTO input)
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

                string? portal = AIChatPortal.Resolve(userContext);
                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = portal is null || accessRequest is null ? null : await chatRepository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                if (portal is null || access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                bool isParish = portal == AIChatLimits.ParishPortal;
                if (!options.Value.ActionsEnabled || portalOptions.Value.GetBaseUri(portal) is null || userContext.RoleId <= 0 || userContext.DioceseId <= 0 || (isParish && userContext.ParishId <= 0))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIActionMessages.NotAvailable;
                    return result;
                }

                var action = AIActionCatalog.Find(portal, input.ActionCode);
                if (action is null || !action.HasForm())
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIActionMessages.FormNotFound;
                    return result;
                }

                var writable = await repository.GetActionWritableFeatureListAsync(new AIActionRightsDTO
                {
                    PortalCode = portal,
                    DioceseId = userContext.DioceseId,
                    ParishId = isParish ? userContext.ParishId : 0,
                    UserId = userContext.UserId,
                    RoleId = userContext.RoleId,
                    FeatureIds = action.FeatureId.ToString(CultureInfo.InvariantCulture)
                });
                if (!writable.Contains(action.FeatureId))
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIAccessNotice.BuildText(portal, language, [action]);
                    return result;
                }

                var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
                var canonical = AIActionRouter.Canonicalize(action, input.Values, today);
                if (canonical.Problems.Count > 0)
                {
                    result.ResultData = new AIActionPrepareResult { Errors = AIActionForms.BuildErrors(action, canonical.Problems) };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = AIActionMessages.FormInvalid;
                    return result;
                }

                long conversationId = input.ConversationId ?? 0;
                if (conversationId > 0)
                {
                    var owned = await chatRepository.GetConversationAsync(new AIChatConversationKeyDTO { Id = conversationId }, userContext.UserId, access.AccountId.Value);
                    if (owned is null || owned.AccountId != access.AccountId.Value)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = AIChatMessages.ConversationNotFound;
                        return result;
                    }
                }

                var proposal = new AIActionRequest { Action = action, Fields = canonical.Values };
                string screenedText = AIActionPayload.BuildScreenText(proposal);
                var routes = await chatRepository.GetPublishedRoutesAsync(portal);
                var foreignNames = await chatRepository.GetForeignTenantNamesAsync(new AIChatForeignNamesDTO { DioceseId = userContext.DioceseId, ParishId = userContext.ParishId, ReplyText = screenedText });
                var verdict = AIChatRuleEngine.ScreenActionValues(screenedText, new AIChatRuleContext { OwnDioceseId = userContext.DioceseId, OwnParishId = userContext.ParishId, PublishedRoutes = routes, ForeignTenantNames = foreignNames, AllowedUrlHosts = options.Value.AllowedReplyHosts });
                if (!verdict.IsAllowed)
                {
                    AppLogger.LogWarning(logger, null, AIActionLogMessages.FormRefused, verdict.Violations[0], userContext.UserId);
                    result.ResultData = new AIActionPrepareResult { Errors = [new AIActionFieldErrorResult { Message = AIChatTexts.Get(verdict.Refusal, language) }] };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = AIActionMessages.FormInvalid;
                    return result;
                }

                if (conversationId == 0)
                {
                    var started = await chatRepository.StartConversationAsync(new AIChatStartDTO { AccountId = access.AccountId.Value, UserId = userContext.UserId, Language = language, Title = ConversionHelper.LimitText(action.Title, AIChatLimits.TitleMaxLength) });
                    conversationId = started.Id ?? 0;
                }

                string userText = AIActionForms.BuildFormText(action, language);
                string reply = AIActionTexts.Get(AIActionText.Prepared, language);
                await chatRepository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.UserRole, Content = userText });
                var storedReply = await chatRepository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = reply });
                var card = await CreateProposalAsync(new AIActionProposalRequest { AccountId = access.AccountId.Value, ConversationId = conversationId, MessageId = storedReply.Id, Portal = portal, Request = proposal });
                if (card is null)
                {
                    reply = AIActionTexts.Get(AIActionText.ProposalFailed, language);
                    await chatRepository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = access.AccountId.Value, ConversationId = conversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = reply });
                }

                result.ResultData = new AIActionPrepareResult { ConversationId = conversationId, UserText = userText, Reply = reply, Card = card };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = card is null ? AIActionMessages.NotAvailable : AIActionMessages.FormPrepared;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.PrepareFailed, input.ActionCode, userContext.UserId);
                result.ResultData = null;
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores a validated proposal as a Pending approval card of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Freeze what the user is asked to approve; nothing is sent to the portal.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIActionService.CreateProposalAsync() -> IAIActionRepository.AddPendingActionAsync().
        /// Validation Details: The request was validated by AIActionRouter against the actions offered to this user.
        /// Business Logic: The canonical payload and its SHA-256 are stored with the title of the card; the proposal waits AIChat:ActionApprovalMinutes; any other waiting proposal of the conversation expires; old waiting proposals
        /// of any user are closed. A failure is logged and gives no card.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 6 and 1.
        /// Response Details: The card; null when it could not be stored.
        /// </remarks>
        /// <param name="request">The account, conversation, message, portal and the validated request.</param>
        /// <returns>The card; null when it could not be stored (logged).</returns>
        public async Task<AIActionCardResult?> CreateProposalAsync(AIActionProposalRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            try
            {
                string payload = AIActionPayload.BuildPayloadJson(request.Request);
                var values = request.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
                await repository.ExpirePendingActionsAsync();
                var row = await repository.AddPendingActionAsync(new AIPendingActionCreateDTO
                {
                    AccountId = request.AccountId,
                    UserId = userContext.UserId,
                    ConversationId = request.ConversationId,
                    MessageId = request.MessageId,
                    PortalCode = request.Portal,
                    ActionCode = request.Request.Action.Code,
                    Title = AIActionPayload.BuildCardTitle(request.Request.Action, values),
                    PayloadJson = payload,
                    PayloadHash = AIActionPayload.ComputeHash(payload),
                    Minutes = options.Value.ActionApprovalMinutes
                });
                if (row is null)
                {
                    return null;
                }

                AppLogger.LogInformation(logger, null, AIActionLogMessages.ProposalCreated, row.Id, row.ActionCode, userContext.UserId, request.Portal);
                return AIActionPayload.BuildCard(row);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.ProposalFailed, request.Request.Action.Code, userContext.UserId);
                return null;
            }
        }

        /// <summary>
        /// Approves a proposal: claims it once, then sends the frozen change to the real portal API with the user's own token and records the outcome.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve button of the approval card.
        /// Request Flow: AIChatController.ApproveAIChatAction() -> AIActionService.ApproveAIChatActionAsync() -> IAIActionRepository (claim, complete), IAIPortalApiClient and IAIChatRepository (the outcome message).
        /// Validation Details: AIChatActionKeyDTOValidator ran before the action (the id is positive); the request must carry a user, a portal token and an allowed account.
        /// Business Logic: 1) The access check runs first (as for a message). 2) With the setting off or no portal address the change is not available. 3) The claim is ONE conditional update Pending to Executing for this user,
        /// account and portal while the proposal is not expired: only the call that moved it sends; a replay, a second click, a rejected or expired proposal sends nothing and reports the stored state (an executed one gives its
        /// stored message again). 4) Before the call the payload hash and the catalog check are repeated; a mismatch completes the proposal as failed and sends nothing. 5) The POST goes to the fixed route of the catalog action
        /// with the user's own bearer token; any answer completes the proposal (a 2xx is executed, anything else failed) with the portal's HTTP status, message and new id; no answer completes it as failed with a request to check
        /// the page; it is never retried. 6) One assistant message records the outcome in the conversation.
        /// Repository Interaction: usp_Access_Resolve, usp_PendingAction_Manage ActionId 3 and 4, usp_Chat_Manage 2.
        /// Response Details: The portal's status (mapped: 2xx Success, 401 or 403 Forbidden, 409 Conflict, other 4xx UnprocessableEntity, no answer or 5xx ServiceUnavailable) and message unchanged, with the card; UnAuthorized;
        /// Forbidden; NotFound; Conflict while it is being saved; UnprocessableEntity for an expired proposal; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The proposal.</param>
        /// <returns>ResultArgs containing the card.</returns>
        public async Task<ResultArgs> ApproveAIChatActionAsync(AIChatActionKeyDTO key)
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

                string? portal = AIChatPortal.Resolve(userContext);
                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = portal is null || accessRequest is null ? null : await chatRepository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                if (portal is null || access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                if (!options.Value.ActionsEnabled || portalOptions.Value.GetBaseUri(portal) is null)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIActionMessages.NotAvailable;
                    return result;
                }

                var owner = new AIPendingActionClaimDTO { Id = key.Id, UserId = userContext.UserId, AccountId = access.AccountId.Value, PortalCode = portal };
                var claimed = await repository.ClaimPendingActionAsync(owner);
                if (claimed is null || claimed.Status == AIActionLimits.StatusPending)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIActionMessages.NotFound;
                    return result;
                }

                if (!claimed.Changed)
                {
                    // A replay, a second click or another tab: nothing is sent; the stored state is reported
                    AppLogger.LogInformation(logger, null, AIActionLogMessages.ApprovalNotExecuted, claimed.Id, userContext.UserId, claimed.Status);
                    result.ResultData = AIActionPayload.BuildCard(claimed);
                    (result.StatusCode, result.StatusMessage) = claimed.Status switch
                    {
                        AIActionLimits.StatusExecuted => (ErrorCodes.Success, claimed.ResultMessage ?? AIActionMessages.PortalSaved),
                        AIActionLimits.StatusFailed => (AIActionPayload.MapStatusCode(claimed.HttpStatus is not null, claimed.HttpStatus ?? 0), claimed.ResultMessage ?? AIActionMessages.PortalRefused),
                        AIActionLimits.StatusExecuting => (ErrorCodes.Conflict, AIActionMessages.AlreadyRunning),
                        AIActionLimits.StatusExpired => (ErrorCodes.UnprocessableEntity, AIActionMessages.Expired),
                        _ => (ErrorCodes.Conflict, AIActionMessages.NotPending)
                    };
                    return result;
                }

                AppLogger.LogInformation(logger, null, AIActionLogMessages.ApprovalClaimed, claimed.Id, claimed.ActionCode, userContext.UserId);
                var watch = Stopwatch.StartNew();
                var response = new AIPortalApiResponse();
                string? failure = null;
                try
                {
                    var action = AIActionCatalog.Find(claimed.PortalCode, claimed.ActionCode);
                    var stored = AIActionPayload.ReadPayloadValues(claimed.PayloadJson);
                    var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
                    var rechecked = action is null || stored is null ? null : AIActionRouter.Canonicalize(action, stored, today);
                    if (action is null || stored is null || rechecked is null || !string.Equals(action.Portal, portal, StringComparison.Ordinal) || !AIActionPayload.HashMatches(claimed.PayloadJson, claimed.PayloadHash)
                        || rechecked.Problems.Count > 0 || rechecked.Values.Count != stored.Count || rechecked.Values.Any(item => !string.Equals(stored.GetValueOrDefault(item.Key), item.Value, StringComparison.Ordinal)))
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.PayloadMismatch, claimed.Id, userContext.UserId);
                        failure = AIActionMessages.PayloadChanged;
                    }
                    else if (!await AIActionRecordCheck.IsUnchangedAsync(portalApi, action, stored, portal))
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.RecordChanged, claimed.Id, userContext.UserId);
                        failure = AIActionMessages.RecordChanged;
                    }
                    else
                    {
                        response = await portalApi.SendAsync(new AIPortalApiRequest { Portal = portal, Route = action.Route, Method = action.Method, Body = AIActionPayload.BuildBody(action, stored) });
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, AIActionLogMessages.PortalCallFailed, claimed.Id, userContext.UserId);
                    response = new AIPortalApiResponse();
                }

                string message = failure ?? (response.Succeeded ? response.Message ?? AIActionMessages.PortalSaved : response.Answered ? response.Message ?? AIActionMessages.PortalRefused : AIActionMessages.NotSent);
                bool succeeded = failure is null && response.Succeeded;
                var completed = await repository.CompletePendingActionAsync(new AIPendingActionCompleteDTO
                {
                    Id = claimed.Id,
                    UserId = userContext.UserId,
                    AccountId = access.AccountId.Value,
                    Status = succeeded ? AIActionLimits.StatusExecuted : AIActionLimits.StatusFailed,
                    HttpStatus = failure is null && response.Answered ? response.HttpStatus : null,
                    ResultMessage = message,
                    ResultRef = succeeded ? response.NewId : null
                });
                var final = completed ?? claimed;
                AppLogger.LogInformation(logger, null, AIActionLogMessages.ActionExecuted, final.Id, final.ActionCode, final.Status, final.HttpStatus ?? 0, (int)watch.ElapsedMilliseconds);
                await AddOutcomeMessageAsync(final, access.AccountId.Value, AIActionTexts.Get(succeeded ? AIActionText.ApprovedLead : failure is null && (!response.Answered || response.HttpStatus >= 500) ? AIActionText.UnconfirmedLead : AIActionText.FailedLead, language) + message);
                result.ResultData = AIActionPayload.BuildCard(final);
                result.StatusCode = succeeded ? ErrorCodes.Success : AIActionPayload.MapStatusCode(failure is null && response.Answered, response.HttpStatus);
                result.StatusMessage = message;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.ApproveFailed, key.Id, userContext.UserId);
                result.ResultData = null;
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a proposal: nothing is sent.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the approval card.
        /// Request Flow: AIChatController.RejectAIChatAction() -> AIActionService.RejectAIChatActionAsync() -> IAIActionRepository.RejectPendingActionAsync() and IAIChatRepository (the outcome message).
        /// Validation Details: AIChatActionKeyDTOValidator ran before the action (the id is positive); the request must carry a user and an allowed account.
        /// Business Logic: Pending to Rejected for this user and account in one conditional update; a proposal already rejected answers the same again (nothing changes); an executed, failed or executing one cannot be rejected;
        /// an expired one is reported as expired. One assistant message records the rejection in the conversation.
        /// Repository Interaction: usp_Access_Resolve, usp_PendingAction_Manage ActionId 5, usp_Chat_Manage 2.
        /// Response Details: Success with the card; UnAuthorized; Forbidden; NotFound; Conflict for a decided proposal; UnprocessableEntity for an expired one; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The proposal.</param>
        /// <returns>ResultArgs containing the card.</returns>
        public async Task<ResultArgs> RejectAIChatActionAsync(AIChatActionKeyDTO key)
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

                string? portal = AIChatPortal.Resolve(userContext);
                var accessRequest = AIChatPortal.BuildAccessRequest(userContext, null);
                var access = portal is null || accessRequest is null ? null : await chatRepository.ResolveChatAccessAsync(accessRequest);
                string language = AIChatTexts.ResolveLanguage(access?.UserLanguage, access?.DefaultLanguage);
                if (portal is null || access?.AccountId is null || !AIChatPortal.IsOwnAccount(userContext, access) || AIChatRuleEngine.EvaluateAccess(access.ReasonCode) == AIChatAccessDecision.Refuse)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = AIChatTexts.GetForReason(access?.ReasonCode ?? (int)AIAssistantReason.NoAccount, language);
                    return result;
                }

                var rejected = await repository.RejectPendingActionAsync(new AIPendingActionKeyDTO { Id = key.Id, UserId = userContext.UserId, AccountId = access.AccountId.Value });
                if (rejected is null || !string.Equals(rejected.PortalCode, portal, StringComparison.Ordinal))
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIActionMessages.NotFound;
                    return result;
                }

                result.ResultData = AIActionPayload.BuildCard(rejected);
                if (rejected.Changed)
                {
                    await AddOutcomeMessageAsync(rejected, access.AccountId.Value, AIActionTexts.Get(AIActionText.Rejected, language));
                }

                (result.StatusCode, result.StatusMessage) = rejected.Status switch
                {
                    AIActionLimits.StatusRejected => (ErrorCodes.Success, AIActionMessages.Rejected),
                    AIActionLimits.StatusExpired => (ErrorCodes.UnprocessableEntity, AIActionMessages.Expired),
                    _ => (ErrorCodes.Conflict, AIActionMessages.NotPending)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.RejectFailed, key.Id, userContext.UserId);
                result.ResultData = null;
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Appends one assistant message to the conversation of a proposal so the history shows how it ended; a failure is logged and never changes the outcome.
        /// </summary>
        /// <param name="row">The proposal.</param>
        /// <param name="accountId">The account of the user.</param>
        /// <param name="text">The text of the message.</param>
        /// <returns>A task that completes when the message is stored (or the failure is logged).</returns>
        public async Task AddOutcomeMessageAsync(AIPendingActionResult row, int accountId, string text)
        {
            ArgumentNullException.ThrowIfNull(row);
            try
            {
                await chatRepository.AddMessageAsync(new AIChatMessageStoreDTO { AccountId = accountId, ConversationId = row.ConversationId, UserId = userContext.UserId, Role = AIChatLimits.AssistantRole, Content = text });
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.OutcomeMessageFailed, row.Id, userContext.UserId);
            }
        }

        #endregion POST Methods
    }
}
