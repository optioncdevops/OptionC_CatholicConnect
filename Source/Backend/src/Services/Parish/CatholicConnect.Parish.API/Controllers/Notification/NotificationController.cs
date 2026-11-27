namespace CatholicConnect.Parish.API.Controllers.Notification
{
    /// <summary>
    /// API controller for the in-app notifications of the Parish microservice (the bell of the header and the Notifications page). Every action needs a signed-in user
    /// and acts on that user's notifications of the parish only. No right is checked (no FeatureAccess): the menu feature 112 Notifications (script 148) controls
    /// only the menu entry, while the bell must work for every role and the data is per user (any signed-in user has notifications).
    /// Service Responsibility:
    /// - INotificationService applies the business rules and returns ResultArgs; the user is the signed-in one, never a value of the request (the legacy read and
    ///   marked the notifications of a user id sent from the browser).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Notification.ControllerDescription)]
    public class NotificationController(INotificationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the signed-in user's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: Client API GET -> NotificationController.GetNotifications() -> INotificationService.GetNotificationsAsync() -> Database.
        /// Validation Details: NotificationQueryDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INotificationService.GetNotificationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of NotificationResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging and the unread filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNotifications)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Notification.GetNotificationsSummary, Description = ParishSwaggerOperationDocs.Notification.GetNotificationsDescription)]
        public async Task<IActionResult> GetNotifications([FromQuery] NotificationQueryDTO query)
        {
            return ApiResultArgs(await service.GetNotificationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the unread count and the five newest unread notifications of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the header.
        /// Request Flow: Client API GET -> NotificationController.GetNotificationSummary() -> INotificationService.GetSummaryAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INotificationService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a NotificationSummaryResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The summary.</returns>
        /// <response code="200">The summary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNotificationSummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Notification.GetNotificationSummarySummary, Description = ParishSwaggerOperationDocs.Notification.GetNotificationSummaryDescription)]
        public async Task<IActionResult> GetNotificationSummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notification of the signed-in user read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: Client API PUT -> NotificationController.MarkNotificationRead() -> INotificationService.MarkReadAsync() -> Database.
        /// Validation Details: NotificationIdDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INotificationService.MarkReadAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The notification.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Marked read.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="404">No such unread notification of the user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.MarkNotificationRead)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Notification.MarkNotificationReadSummary, Description = ParishSwaggerOperationDocs.Notification.MarkNotificationReadDescription)]
        public async Task<IActionResult> MarkNotificationRead([FromBody] NotificationIdDTO input)
        {
            return ApiResultArgs(await service.MarkReadAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks every unread notification of the signed-in user read.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark All Read button.
        /// Request Flow: Client API PUT -> NotificationController.MarkAllNotificationsRead() -> INotificationService.MarkAllReadAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INotificationService.MarkAllReadAsync().
        /// Response Details: Standard ResultArgs holding the number of rows marked with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Marked read.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.MarkAllNotificationsRead)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Notification.MarkAllNotificationsReadSummary, Description = ParishSwaggerOperationDocs.Notification.MarkAllNotificationsReadDescription)]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            return ApiResultArgs(await service.MarkAllReadAsync(), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one notification of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notifications page.
        /// Request Flow: Client API DELETE -> NotificationController.DeleteNotification() -> INotificationService.DeleteAsync() -> Database.
        /// Validation Details: The token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INotificationService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="404">No such notification of the user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteNotification)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Notification.DeleteNotificationSummary, Description = ParishSwaggerOperationDocs.Notification.DeleteNotificationDescription)]
        public async Task<IActionResult> DeleteNotification([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
