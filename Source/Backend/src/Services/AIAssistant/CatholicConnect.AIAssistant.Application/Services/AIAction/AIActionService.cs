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

        #endregion GET Methods

        #region POST Methods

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
                await AddOutcomeMessageAsync(final, access.AccountId.Value, AIActionTexts.Get(succeeded ? AIActionText.ApprovedLead : AIActionText.FailedLead, language) + message);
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
