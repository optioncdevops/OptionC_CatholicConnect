namespace CatholicConnect.AIAssistant.API.Controllers.AIChat
{
    /// <summary>
    /// API controller for the AI chat of the Diocese and Parish portals. It is [Authorize] only and deliberately has no [StaffAccess]: the caller is a portal user (audience
    /// CatholicConnect.Clients), and the diocese, parish and user come from the verified token, never from the request. The chat itself never performs a write: it explains, links to pages and, when staff switch actions on, prepares a change for the user's approval; the Approve and Reject actions here decide an approval card (the approved change goes to the real portal API with the user's own token).
    /// Service Responsibility:
    /// - IAIChatService runs the access check, the rules and page packs, the provider call, the rule enforcement engine, the usage record and the conversation text.
    /// - IAIActionService decides the approval cards (approve and reject).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.AIAssistant)]
    [SwaggerTag(AIAssistantSwaggerOperationDocs.AIChat.ControllerDescription)]
    public class AIChatController(IAIChatService service, IAIActionService actionService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the signed-in user's own conversations, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the conversation list of the chat panel.
        /// Request Flow: Client API GET -> AIChatController.GetAIChatConversationList() -> IAIChatService.GetAIChatConversationListAsync() -> Database.
        /// Validation Details: AIChatConversationQueryDTOValidator runs before the action (paging).
        /// Business Logic: None at the controller level; delegates to the service layer, which takes the user from the token.
        /// Service Interaction: Calls IAIChatService.GetAIChatConversationListAsync().
        /// Response Details: Standard ResultArgs holding the page with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging columns.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIChatConversationList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatConversationListSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatConversationListDescription)]
        public async Task<IActionResult> GetAIChatConversationList([FromQuery] AIChatConversationQueryDTO query)
        {
            return ApiResultArgs(await service.GetAIChatConversationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one of the signed-in user's conversations with its latest messages.
        /// </summary>
        /// <remarks>
        /// Purpose: Open a conversation in the chat panel.
        /// Request Flow: Client API GET -> AIChatController.GetAIChatConversationById() -> IAIChatService.GetAIChatConversationByIdAsync() -> Database.
        /// Validation Details: AIChatConversationKeyDTOValidator runs before the action (the id is positive).
        /// Business Logic: None at the controller level; delegates to the service layer, which reads the conversation with the user of the token in the predicate.
        /// Service Interaction: Calls IAIChatService.GetAIChatConversationByIdAsync().
        /// Response Details: Standard ResultArgs holding the conversation and its messages with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The conversation.</param>
        /// <returns>The conversation and its latest messages, oldest first.</returns>
        /// <response code="200">The conversation.</response>
        /// <response code="400">The id is invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation does not exist or is not the user's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIChatConversationById)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatConversationByIdSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatConversationByIdDescription)]
        public async Task<IActionResult> GetAIChatConversationById([FromQuery] AIChatConversationKeyDTO key)
        {
            return ApiResultArgs(await service.GetAIChatConversationByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Lists the models the signed-in user can pick for the chat.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the model picker of the chat panel.
        /// Request Flow: Client API GET -> AIChatController.GetAIChatModelList() -> IAIChatService.GetAIChatModelListAsync() -> Database.
        /// Validation Details: None (no input); the diocese, parish and user come from the token, never from the request.
        /// Business Logic: None at the controller level; the service applies the same access rules as starting a conversation.
        /// Service Interaction: Calls IAIChatService.GetAIChatModelListAsync().
        /// Response Details: Standard ResultArgs holding a list of AIChatModelResult (Id, DisplayName, SizeTier, IsDefault) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The models the user can pick, smallest first, the default flagged.</returns>
        /// <response code="200">The models.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The assistant is not available for this user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIChatModelList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatModelListSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatModelListDescription)]
        public async Task<IActionResult> GetAIChatModelList()
        {
            return ApiResultArgs(await service.GetAIChatModelListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Lists the in-chat forms the signed-in user's role may fill in, and the ones it may not.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Forms menu of the chat panel.
        /// Request Flow: Client API GET -> AIChatController.GetAIChatActionFormList() -> IAIActionService.GetAIChatActionFormListAsync() -> Database.
        /// Validation Details: None (no input); the portal, diocese, parish, user and role come from the token, never from the request.
        /// Business Logic: None at the controller level; the service reads the Read/Write right of the role on the page of each form, fresh.
        /// Service Interaction: Calls IAIActionService.GetAIChatActionFormListAsync().
        /// Response Details: Standard ResultArgs holding an AIActionFormListResult (forms, notAllowed, accessNotice) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The forms the role may fill in, the forms it may not and the notice to ask for access.</returns>
        /// <response code="200">The forms (both lists are empty when changes through the assistant are off).</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The assistant is not available for this user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.AIAssistant.GetAIChatActionFormList)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatActionFormListSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.GetAIChatActionFormListDescription)]
        public async Task<IActionResult> GetAIChatActionFormList()
        {
            return ApiResultArgs(await actionService.GetAIChatActionFormListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks the values of an in-chat form and stores the change as an approval card.
        /// </summary>
        /// <remarks>
        /// Purpose: The Prepare button of an in-chat form.
        /// Request Flow: Client API POST -> AIChatController.PrepareAIChatAction() -> IAIActionService.PrepareAIChatActionAsync() -> Database.
        /// Validation Details: AIChatActionPrepareDTOValidator runs before the action (a code, at most 30 values, each at most 4000 characters); the service checks each value with the rules of the action.
        /// Business Logic: None at the controller level; the service checks the right, the values and the screen, then stores two messages and the card. Nothing is saved to a portal until the card is approved.
        /// Service Interaction: Calls IAIActionService.PrepareAIChatActionAsync().
        /// Response Details: Standard ResultArgs holding an AIActionPrepareResult (the card, or the errors per field) with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The conversation (or none), the action code and the values.</param>
        /// <returns>The card, or the values that cannot be used.</returns>
        /// <response code="200">The card was stored, or the values are returned against their fields.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">The role has no Read/Write right on the page of the form, or changes through the assistant are off.</response>
        /// <response code="404">The form does not exist, or the conversation is not the user's.</response>
        /// <response code="429">The user prepares changes too fast (per-user limit).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.PrepareAIChatAction)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.PrepareAIChatActionSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.PrepareAIChatActionDescription)]
        public async Task<IActionResult> PrepareAIChatAction([FromBody] AIChatActionPrepareDTO input)
        {
            return ApiResultArgs(await actionService.PrepareAIChatActionAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts an empty conversation for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Chat button of the chat panel.
        /// Request Flow: Client API POST -> AIChatController.StartAIChatConversation() -> IAIChatService.StartAIChatConversationAsync() -> Database.
        /// Validation Details: AIChatStartConversationDTOValidator runs before the action (the optional model id is positive); the body may be left out; the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAIChatService.StartAIChatConversationAsync().
        /// Response Details: Standard ResultArgs holding the new conversation id with status 201, or 401, 403, 500.
        /// </remarks>
        /// <param name="input">The optional model the user wants to use.</param>
        /// <returns>The new conversation identifier and the model.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The model id is not valid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="422">The model is not available for the organization.</response>
        /// <response code="429">The user starts conversations too fast (per-user limit).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.StartAIChatConversation)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.StartAIChatConversationSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.StartAIChatConversationDescription)]
        public async Task<IActionResult> StartAIChatConversation([FromBody] AIChatStartConversationDTO? input)
        {
            return ApiResultArgs(await service.StartAIChatConversationAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sends one message to the assistant and returns its answer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send button of the chat panel.
        /// Request Flow: Client API POST -> AIChatController.SendAIChatMessage() -> IAIChatService.SendAIChatMessageAsync() -> the provider adapter and Database.
        /// Validation Details: AIChatMessageDTOValidator runs before the action (message 1 to 4000 characters, the route empty or a path).
        /// Business Logic: None at the controller level; the service checks access, screens the message and the answer with the rule engine, records the usage and stores the text.
        /// Service Interaction: Calls IAIChatService.SendAIChatMessageAsync().
        /// Response Details: Standard ResultArgs holding an AIChatReplyResult (conversationId, reply, isBlocked, isRefused, warningText, language) with status 200 (also when the token limit blocked the
        /// message or a safety rule refused it), or 400, 401, 403, 404, 500, 503 (the provider cannot answer).
        /// </remarks>
        /// <param name="input">The conversation (or none), the message and the page route.</param>
        /// <returns>The answer.</returns>
        /// <response code="200">The answer, the block text or a refusal text.</response>
        /// <response code="400">The message is invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation does not exist or is not the user's.</response>
        /// <response code="429">The user sends messages too fast, or already has a message in flight (per-user limit).</response>
        /// <response code="500">Internal server error occurred.</response>
        /// <response code="503">The provider could not answer.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.SendPolicyName)]
        [ActionName(ApiActionName.AIAssistant.SendAIChatMessage)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.SendAIChatMessageSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.SendAIChatMessageDescription)]
        public async Task<IActionResult> SendAIChatMessage([FromBody] AIChatMessageDTO input)
        {
            return ApiResultArgs(await service.SendAIChatMessageAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Approves an approval card: the prepared change is sent to the real portal API with the signed-in user's own token.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve button of the chat's approval card.
        /// Request Flow: AIChatController.ApproveAIChatAction() -> IAIActionService.ApproveAIChatActionAsync().
        /// Validation Details: AIChatActionKeyDTOValidator runs before the action (the id is positive); the card must belong to the signed-in user and be Pending.
        /// Business Logic: One conditional claim (at most once), then one call to the portal API with the user's own bearer token; the portal's status and message are returned unchanged with the card.
        /// Repository Interaction: Through the service (usp_PendingAction_Manage 3 and 4).
        /// Response Details: 200 with the card; 403, 404, 409, 422 or 503 with the portal's or the service's own message.
        /// </remarks>
        /// <param name="input">The card to approve.</param>
        /// <returns>The card with the portal's status and message.</returns>
        /// <response code="200">The change was saved by the portal, or the stored outcome of an earlier approval.</response>
        /// <response code="403">The user may not approve it, or the portal refused it for the user's rights.</response>
        /// <response code="404">The card is not the user's.</response>
        /// <response code="409">The card is being saved, or was already decided, or the portal reported a conflict.</response>
        /// <response code="422">The card expired, or the portal refused the values.</response>
        /// <response code="503">The portal gave no usable answer.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.ApproveAIChatAction)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.ApproveAIChatActionSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.ApproveAIChatActionDescription)]
        public async Task<IActionResult> ApproveAIChatAction([FromBody] AIChatActionKeyDTO input)
        {
            return ApiResultArgs(await actionService.ApproveAIChatActionAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Rejects an approval card: nothing is sent to the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the chat's approval card.
        /// Request Flow: AIChatController.RejectAIChatAction() -> IAIActionService.RejectAIChatActionAsync().
        /// Validation Details: AIChatActionKeyDTOValidator runs before the action (the id is positive); the card must belong to the signed-in user.
        /// Business Logic: Pending to Rejected in one conditional update.
        /// Repository Interaction: Through the service (usp_PendingAction_Manage 5).
        /// Response Details: 200 with the card; 403, 404, 409 or 422 with the service's message.
        /// </remarks>
        /// <param name="input">The card to reject.</param>
        /// <returns>The card.</returns>
        /// <response code="200">The card was rejected.</response>
        /// <response code="403">The user may not use the assistant.</response>
        /// <response code="404">The card is not the user's.</response>
        /// <response code="409">The card was already decided.</response>
        /// <response code="422">The card had already expired.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.RejectAIChatAction)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.RejectAIChatActionSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.RejectAIChatActionDescription)]
        public async Task<IActionResult> RejectAIChatAction([FromBody] AIChatActionKeyDTO input)
        {
            return ApiResultArgs(await actionService.RejectAIChatActionAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Renames one of the signed-in user's conversations.
        /// </summary>
        /// <remarks>
        /// Purpose: Rename a chat in the history of the chat panel.
        /// Request Flow: Client API POST -> AIChatController.RenameAIChatConversation() -> IAIChatService.RenameAIChatConversationAsync() -> Database.
        /// Validation Details: AIChatRenameDTOValidator runs before the action; the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer, which takes the user from the token.
        /// Service Interaction: Calls IAIChatService.RenameAIChatConversationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The request body.</param>
        /// <returns>The status and message.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation or the answer does not exist or is not the user's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.RenameAIChatConversation)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.RenameAIChatConversationSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.RenameAIChatConversationDescription)]
        public async Task<IActionResult> RenameAIChatConversation([FromBody] AIChatRenameDTO input)
        {
            return ApiResultArgs(await service.RenameAIChatConversationAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Marks one of the signed-in user's conversations as a favorite or takes the mark away.
        /// </summary>
        /// <remarks>
        /// Purpose: Star a chat in the history of the chat panel, or remove the star.
        /// Request Flow: Client API POST -> AIChatController.SetAIChatConversationFavorite() -> IAIChatService.SetAIChatConversationFavoriteAsync() -> Database.
        /// Validation Details: AIChatFavoriteDTOValidator runs before the action; the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer, which takes the user from the token.
        /// Service Interaction: Calls IAIChatService.SetAIChatConversationFavoriteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The request body.</param>
        /// <returns>The status and message.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation or the answer does not exist or is not the user's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.SetAIChatConversationFavorite)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.SetAIChatConversationFavoriteSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.SetAIChatConversationFavoriteDescription)]
        public async Task<IActionResult> SetAIChatConversationFavorite([FromBody] AIChatFavoriteDTO input)
        {
            return ApiResultArgs(await service.SetAIChatConversationFavoriteAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Removes one of the signed-in user's conversations from the history.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete a chat from the history of the chat panel.
        /// Request Flow: Client API POST -> AIChatController.ArchiveAIChatConversation() -> IAIChatService.ArchiveAIChatConversationAsync() -> Database.
        /// Validation Details: AIChatConversationKeyDTOValidator runs before the action; the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer, which takes the user from the token.
        /// Service Interaction: Calls IAIChatService.ArchiveAIChatConversationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The request body.</param>
        /// <returns>The status and message.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation or the answer does not exist or is not the user's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.ArchiveAIChatConversation)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.ArchiveAIChatConversationSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.ArchiveAIChatConversationDescription)]
        public async Task<IActionResult> ArchiveAIChatConversation([FromBody] AIChatConversationKeyDTO key)
        {
            return ApiResultArgs(await service.ArchiveAIChatConversationAsync(key), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the thumbs the signed-in user gives to one answer.
        /// </summary>
        /// <remarks>
        /// Purpose: The thumbs up and down buttons under an answer.
        /// Request Flow: Client API POST -> AIChatController.SaveAIChatFeedback() -> IAIChatService.SaveAIChatFeedbackAsync() -> Database.
        /// Validation Details: AIChatFeedbackDTOValidator runs before the action; the token must be valid.
        /// Business Logic: None at the controller level; delegates to the service layer, which takes the user from the token.
        /// Service Interaction: Calls IAIChatService.SaveAIChatFeedbackAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The request body.</param>
        /// <returns>The status and message.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The assistant is not available to the user.</response>
        /// <response code="404">The conversation or the answer does not exist or is not the user's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AIChatRateLimit.StartPolicyName)]
        [ActionName(ApiActionName.AIAssistant.SaveAIChatFeedback)]
        [SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.AIChat.SaveAIChatFeedbackSummary, Description = AIAssistantSwaggerOperationDocs.AIChat.SaveAIChatFeedbackDescription)]
        public async Task<IActionResult> SaveAIChatFeedback([FromBody] AIChatFeedbackDTO input)
        {
            return ApiResultArgs(await service.SaveAIChatFeedbackAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
