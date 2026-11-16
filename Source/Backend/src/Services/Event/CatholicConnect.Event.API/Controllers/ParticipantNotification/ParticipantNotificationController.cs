namespace CatholicConnect.Event.API.Controllers.ParticipantNotification
{
    /// <summary>
    /// API controller of the notifications of the signed-in participant in the Event microservice. Every action needs a participant token (the Participant scheme,
    /// decision P5-1); a participant reads and marks only their own notifications (decision P5-13).
    /// Service Responsibility:
    /// - IParticipantNotificationService returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.ParticipantNotification.ControllerDescription)]
    public class ParticipantNotificationController(IParticipantNotificationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the participant's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: Client API GET -> ParticipantNotificationController.GetNotifications() -> IParticipantNotificationService.GetNotificationListAsync() -> Database.
        /// Validation Details: ParticipantPageQueryDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantNotificationService.GetNotificationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParticipantNotificationResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetNotifications)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantNotification.GetNotificationsSummary, Description = EventSwaggerOperationDocs.ParticipantNotification.GetNotificationsDescription)]
        public async Task<IActionResult> GetNotifications([FromQuery] ParticipantPageQueryDTO query)
        {
            return ApiResultArgs(await service.GetNotificationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the unread count and the latest five notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the portal header.
        /// Request Flow: Client API GET -> ParticipantNotificationController.GetNotificationSummary() -> IParticipantNotificationService.GetNotificationSummaryAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantNotificationService.GetNotificationSummaryAsync().
        /// Response Details: Standard ResultArgs holding a NotificationSummaryResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetNotificationSummary)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantNotification.GetNotificationSummarySummary, Description = EventSwaggerOperationDocs.ParticipantNotification.GetNotificationSummaryDescription)]
        public async Task<IActionResult> GetNotificationSummary()
        {
            return ApiResultArgs(await service.GetNotificationSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a notification of the participant read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: Client API PUT -> ParticipantNotificationController.MarkNotificationRead() -> IParticipantNotificationService.MarkNotificationReadAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantNotificationService.MarkNotificationReadAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Marked read.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such notification of the participant.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.MarkNotificationRead)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantNotification.MarkNotificationReadSummary, Description = EventSwaggerOperationDocs.ParticipantNotification.MarkNotificationReadDescription)]
        public async Task<IActionResult> MarkNotificationRead([FromQuery] int id)
        {
            return ApiResultArgs(await service.MarkNotificationReadAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
