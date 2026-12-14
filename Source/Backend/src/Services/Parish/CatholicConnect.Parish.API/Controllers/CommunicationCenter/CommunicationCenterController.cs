namespace CatholicConnect.Parish.API.Controllers.CommunicationCenter
{
    /// <summary>
    /// API controller for the Communication Center of the Parish microservice: alert preferences with news categories, prayer requests, messages with the
    /// parish office and newsletter subscriptions. Every action needs a signed-in user and acts on that user and parish only. No right is checked (no
    /// FeatureAccess): the data is per user, like NotificationController; the clergy list is refused to a member by the service.
    /// Service Responsibility:
    /// - ICommunicationCenterService applies the business rules and returns ResultArgs; the user and the parish come from the token.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CommunicationCenter.ControllerDescription)]
    public class CommunicationCenterController(ICommunicationCenterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Answers the alert preferences and the news category switches of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The SMS, Email And Notifications tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetCommunicationPreferences() -> ICommunicationCenterService.GetPreferencesAsync() -> Database.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPreferencesAsync().
        /// Response Details: Standard ResultArgs holding CommunicationPreferenceResult, or the error status.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunicationPreferences)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetCommunicationPreferencesSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetCommunicationPreferencesDescription)]
        public async Task<IActionResult> GetCommunicationPreferences()
        {
            return ApiResultArgs(await service.GetPreferencesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the live prayer wall of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer wall of the Prayer Requests tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetPrayerWall() -> ICommunicationCenterService.GetPrayerRequestsAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPrayerRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerRequestResult, or the error status.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrayerWall)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetPrayerWallSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetPrayerWallDescription)]
        public async Task<IActionResult> GetPrayerWall([FromQuery] CommunicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetPrayerRequestsAsync(DefaultNumber.Three, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the prayer requests of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: My Requests of the Prayer Requests tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetMyPrayerRequests() -> ICommunicationCenterService.GetPrayerRequestsAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPrayerRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerRequestResult, or the error status.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyPrayerRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetMyPrayerRequestsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetMyPrayerRequestsDescription)]
        public async Task<IActionResult> GetMyPrayerRequests([FromQuery] CommunicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetPrayerRequestsAsync(DefaultNumber.Four, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the prayer requests the clergy see (refused to a member).
        /// </summary>
        /// <remarks>
        /// Purpose: Clergy Only Requests of the Prayer Requests tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetClergyPrayerRequests() -> ICommunicationCenterService.GetPrayerRequestsAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPrayerRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PrayerRequestResult, or the error status.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetClergyPrayerRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetClergyPrayerRequestsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetClergyPrayerRequestsDescription)]
        public async Task<IActionResult> GetClergyPrayerRequests([FromQuery] CommunicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetPrayerRequestsAsync(DefaultNumber.Five, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the conversations the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The inbox of the Messages tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetConversations() -> ICommunicationCenterService.GetConversationsAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetConversationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ConversationResult, or the error status.
        /// </remarks>
        /// <param name="query">The paging and the subject search.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConversations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationsDescription)]
        public async Task<IActionResult> GetConversations([FromQuery] CommunicationQueryDTO query)
        {
            return ApiResultArgs(await service.GetConversationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers the pastor and the associate pastors of the parish a new message can go to.
        /// </summary>
        /// <remarks>
        /// Purpose: The To list of New Message.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetMessageRecipients() -> ICommunicationCenterService.GetMessageRecipientsAsync() -> Database.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetMessageRecipientsAsync().
        /// Response Details: Standard ResultArgs holding the list of MessageRecipientResult, or the error status.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMessageRecipients)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetMessageRecipientsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetMessageRecipientsDescription)]
        public async Task<IActionResult> GetMessageRecipients()
        {
            return ApiResultArgs(await service.GetMessageRecipientsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the messages of a conversation.
        /// </summary>
        /// <remarks>
        /// Purpose: The open conversation of the Messages tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetConversationMessages() -> ICommunicationCenterService.GetConversationMessagesAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetConversationMessagesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ConversationMessageResult, or the error status.
        /// </remarks>
        /// <param name="query">The conversation and the paging.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConversationMessages)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationMessagesSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationMessagesDescription)]
        public async Task<IActionResult> GetConversationMessages([FromQuery] ConversationMessageQueryDTO query)
        {
            return ApiResultArgs(await service.GetConversationMessagesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers the newsletter publications with the subscriptions of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Newsletters tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetNewsletterSubscriptions() -> ICommunicationCenterService.GetNewsletterSubscriptionsAsync() -> Database.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetNewsletterSubscriptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of NewsletterSubscriptionResult, or the error status.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNewsletterSubscriptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetNewsletterSubscriptionsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetNewsletterSubscriptionsDescription)]
        public async Task<IActionResult> GetNewsletterSubscriptions()
        {
            return ApiResultArgs(await service.GetNewsletterSubscriptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one file attached to a message of a conversation the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Open an attachment of a message; the browser never receives a path.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetConversationAttachment() -> ICommunicationCenterService.GetAttachmentAsync() -> Database and file folder.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetAttachmentAsync().
        /// Response Details: The file with its type and name with status 200, or the ResultArgs envelope with 401, 404, 500.
        /// </remarks>
        /// <param name="id">The attachment.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="404">No such attachment in a conversation of the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConversationAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationAttachmentSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetConversationAttachmentDescription)]
        public async Task<IActionResult> GetConversationAttachment([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers one page of the pastor letters or the parish bulletins of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastor And Bulletin tab.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetPastorPosts() -> ICommunicationCenterService.GetPastorPostsAsync() -> Database.
        /// Validation Details: PastorPostQueryDTOValidator runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPastorPostsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PastorPostResult, or the error status.
        /// </remarks>
        /// <param name="query">The kind (1 letter, 2 bulletin) and the paging.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPastorPosts)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetPastorPostsSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetPastorPostsDescription)]
        public async Task<IActionResult> GetPastorPosts([FromQuery] PastorPostQueryDTO query)
        {
            return ApiResultArgs(await service.GetPastorPostsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Answers the count of posts of the last 7 days and whether the caller may publish.
        /// </summary>
        /// <remarks>
        /// Purpose: The tile of the Pastor And Bulletin tab and its Publish button.
        /// Request Flow: Client API GET -> CommunicationCenterController.GetPastorPostSummary() -> ICommunicationCenterService.GetPastorPostSummaryAsync() -> Database.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.GetPastorPostSummaryAsync().
        /// Response Details: Standard ResultArgs holding PastorPostSummaryResult, or the error status.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPastorPostSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.GetPastorPostSummarySummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.GetPastorPostSummaryDescription)]
        public async Task<IActionResult> GetPastorPostSummary()
        {
            return ApiResultArgs(await service.GetPastorPostSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Answers a new prayer request of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit A Prayer Request.
        /// Request Flow: Client API POST -> CommunicationCenterController.SavePrayerRequest() -> ICommunicationCenterService.AddPrayerRequestAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.AddPrayerRequestAsync().
        /// Response Details: Standard ResultArgs holding the new identifier, or the error status.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePrayerRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.SavePrayerRequestSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.SavePrayerRequestDescription)]
        public async Task<IActionResult> SavePrayerRequest([FromBody] PrayerRequestDTO input)
        {
            return ApiResultArgs(await service.AddPrayerRequestAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Answers a new conversation with the parish office.
        /// </summary>
        /// <remarks>
        /// Purpose: New Message.
        /// Request Flow: Client API POST -> CommunicationCenterController.StartConversation() -> ICommunicationCenterService.StartConversationAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.StartConversationAsync().
        /// Response Details: Standard ResultArgs holding the new identifier, or the error status.
        /// </remarks>
        /// <param name="input">The subject and the first message.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.StartConversation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.StartConversationSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.StartConversationDescription)]
        public async Task<IActionResult> StartConversation([FromBody] ConversationStartDTO input)
        {
            return ApiResultArgs(await service.StartConversationAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Answers a message added to a conversation.
        /// </summary>
        /// <remarks>
        /// Purpose: Send in the open conversation.
        /// Request Flow: Client API POST -> CommunicationCenterController.ReplyConversation() -> ICommunicationCenterService.ReplyConversationAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.ReplyConversationAsync().
        /// Response Details: Standard ResultArgs holding the new message id, or the error status.
        /// </remarks>
        /// <param name="input">The conversation and the message.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ReplyConversation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.ReplyConversationSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.ReplyConversationDescription)]
        public async Task<IActionResult> ReplyConversation([FromBody] ConversationReplyDTO input)
        {
            return ApiResultArgs(await service.ReplyConversationAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Answers a file stored on the caller's own message.
        /// </summary>
        /// <remarks>
        /// Purpose: The paperclip of the reply box: each chosen file is sent here after ReplyConversation answered the message id.
        /// Request Flow: Client API POST (multipart) -> CommunicationCenterController.SaveConversationAttachment() -> ICommunicationCenterService.AddAttachmentAsync() -> File folder and Database.
        /// Validation Details: ConversationAttachmentDTOValidator runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.AddAttachmentAsync().
        /// Response Details: Standard ResultArgs holding the new attachment id with status 201, or 400, 401, 404, 409, 415, 500.
        /// </remarks>
        /// <param name="input">The message and the file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Stored.</response>
        /// <response code="400">No file, too large, or the name is too long.</response>
        /// <response code="404">Not the caller's message, or sent more than 30 minutes ago.</response>
        /// <response code="409">The message already has 5 files.</response>
        /// <response code="415">Not a PDF, JPG, PNG or WebP file.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveConversationAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.SaveConversationAttachmentSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.SaveConversationAttachmentDescription)]
        public async Task<IActionResult> SaveConversationAttachment([FromForm] ConversationAttachmentDTO input)
        {
            return ApiResultArgs(await service.AddAttachmentAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Answers a new pastor letter or parish bulletin.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish on the Pastor And Bulletin tab.
        /// Request Flow: Client API POST -> CommunicationCenterController.SavePastorPost() -> ICommunicationCenterService.AddPastorPostAsync() -> Database.
        /// Validation Details: PastorPostDTOValidator runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; the service refuses a member.
        /// Service Interaction: Calls ICommunicationCenterService.AddPastorPostAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The post.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Published.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">A member may not publish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePastorPost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.SavePastorPostSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.SavePastorPostDescription)]
        public async Task<IActionResult> SavePastorPost([FromBody] PastorPostDTO input)
        {
            return ApiResultArgs(await service.AddPastorPostAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Answers the stored alert preferences of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save on the SMS, Email And Notifications tab.
        /// Request Flow: Client API PUT -> CommunicationCenterController.SaveCommunicationPreferences() -> ICommunicationCenterService.SavePreferencesAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.SavePreferencesAsync().
        /// Response Details: Standard ResultArgs holding no data, or the error status.
        /// </remarks>
        /// <param name="input">The preferences.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveCommunicationPreferences)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.SaveCommunicationPreferencesSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.SaveCommunicationPreferencesDescription)]
        public async Task<IActionResult> SaveCommunicationPreferences([FromBody] CommunicationPreferenceDTO input)
        {
            return ApiResultArgs(await service.SavePreferencesAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers the I prayed mark turned on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The I Prayed button of the prayer wall.
        /// Request Flow: Client API PUT -> CommunicationCenterController.TogglePrayerRequestPrayed() -> ICommunicationCenterService.TogglePrayedAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.TogglePrayedAsync().
        /// Response Details: Standard ResultArgs holding 1 (added) or 2 (removed), or the error status.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.TogglePrayerRequestPrayed)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.TogglePrayerRequestPrayedSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.TogglePrayerRequestPrayedDescription)]
        public async Task<IActionResult> TogglePrayerRequestPrayed([FromBody] CommunicationIdDTO input)
        {
            return ApiResultArgs(await service.TogglePrayedAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers the unread messages of a conversation marked read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a conversation.
        /// Request Flow: Client API PUT -> CommunicationCenterController.MarkConversationRead() -> ICommunicationCenterService.MarkConversationReadAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.MarkConversationReadAsync().
        /// Response Details: Standard ResultArgs holding the number marked, or the error status.
        /// </remarks>
        /// <param name="input">The conversation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.MarkConversationRead)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.MarkConversationReadSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.MarkConversationReadDescription)]
        public async Task<IActionResult> MarkConversationRead([FromBody] CommunicationIdDTO input)
        {
            return ApiResultArgs(await service.MarkConversationReadAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers one newsletter subscription stored.
        /// </summary>
        /// <remarks>
        /// Purpose: The subscribe switch of the Newsletters tab.
        /// Request Flow: Client API PUT -> CommunicationCenterController.SaveNewsletterSubscription() -> ICommunicationCenterService.SaveNewsletterSubscriptionAsync() -> Database.
        /// Validation Details: The validator of the argument runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.SaveNewsletterSubscriptionAsync().
        /// Response Details: Standard ResultArgs holding no data, or the error status.
        /// </remarks>
        /// <param name="input">The publication and the switch.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveNewsletterSubscription)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.SaveNewsletterSubscriptionSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.SaveNewsletterSubscriptionDescription)]
        public async Task<IActionResult> SaveNewsletterSubscription([FromBody] NewsletterSubscriptionDTO input)
        {
            return ApiResultArgs(await service.SaveNewsletterSubscriptionAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers every newsletter subscription turned off.
        /// </summary>
        /// <remarks>
        /// Purpose: Unsubscribe From All Newsletters.
        /// Request Flow: Client API PUT -> CommunicationCenterController.UnsubscribeAllNewsletters() -> ICommunicationCenterService.UnsubscribeAllNewslettersAsync() -> Database.
        /// Validation Details: The token must carry a user of a parish.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunicationCenterService.UnsubscribeAllNewslettersAsync().
        /// Response Details: Standard ResultArgs holding the number changed, or the error status.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Done.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UnsubscribeAllNewsletters)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.UnsubscribeAllNewslettersSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.UnsubscribeAllNewslettersDescription)]
        public async Task<IActionResult> UnsubscribeAllNewsletters()
        {
            return ApiResultArgs(await service.UnsubscribeAllNewslettersAsync(), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers a pastor letter or parish bulletin removed.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on the Pastor And Bulletin tab.
        /// Request Flow: Client API PUT -> CommunicationCenterController.DeletePastorPost() -> ICommunicationCenterService.DeletePastorPostAsync() -> Database.
        /// Validation Details: CommunicationIdDTOValidator runs before the action; the token must carry a user of a parish.
        /// Business Logic: None at the controller level; the service refuses a member.
        /// Service Interaction: Calls ICommunicationCenterService.DeletePastorPostAsync().
        /// Response Details: Standard ResultArgs holding no data, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The post.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">A member may not remove posts.</response>
        /// <response code="404">No such post in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.DeletePastorPost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunicationCenter.DeletePastorPostSummary, Description = ParishSwaggerOperationDocs.CommunicationCenter.DeletePastorPostDescription)]
        public async Task<IActionResult> DeletePastorPost([FromBody] CommunicationIdDTO input)
        {
            return ApiResultArgs(await service.DeletePastorPostAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
