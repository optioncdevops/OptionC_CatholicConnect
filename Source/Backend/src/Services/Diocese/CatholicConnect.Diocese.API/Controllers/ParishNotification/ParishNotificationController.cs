namespace CatholicConnect.Diocese.API.Controllers.ParishNotification
{
    /// <summary>
    /// API controller for the parish half of the Notification page of the signed-in user's diocese in the Diocese microservice (menu feature "Notification", owner decision O4: one notification
    /// page, two kinds of recipient; the school half is forwarded to the legacy system by LegacyDioceseController).
    /// Service Responsibility:
    /// - IParishNotificationService applies the business rules and returns ResultArgs; every action is limited to the user's diocese, taken from the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Notification)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.ParishNotification.ControllerDescription)]
    public class ParishNotificationController(IParishNotificationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the notifications the diocese sent to parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The notification list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ParishNotificationController.GetParishNotifications() -> IParishNotificationService.GetParishNotificationListAsync() -> Database.
        /// Validation Details: ParishNotificationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishNotificationService.GetParishNotificationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParishNotificationSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishNotifications)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationsSummary, Description = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationsDescription)]
        public async Task<IActionResult> GetParishNotifications([FromQuery] ParishNotificationQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishNotificationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one notification the diocese sent to parishes, with its text and its parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only dialog of a notification.
        /// Request Flow: Client API GET -> ParishNotificationController.GetParishNotification() -> IParishNotificationService.GetParishNotificationByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishNotificationService.GetParishNotificationByIdAsync().
        /// Response Details: Standard ResultArgs holding a ParishNotificationResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The notification.</returns>
        /// <response code="200">The notification.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such notification in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishNotification)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationSummary, Description = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationDescription)]
        public async Task<IActionResult> GetParishNotification([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetParishNotificationByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the vicariates and the parishes of the notification form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate select and the parish picker of the form.
        /// Request Flow: Client API GET -> ParishNotificationController.GetParishNotificationOptions() -> IParishNotificationService.GetParishNotificationOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishNotificationService.GetParishNotificationOptionsAsync().
        /// Response Details: Standard ResultArgs holding the vicariates and the parishes with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishNotificationOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationOptionsSummary, Description = DioceseSwaggerOperationDocs.ParishNotification.GetParishNotificationOptionsDescription)]
        public async Task<IActionResult> GetParishNotificationOptions()
        {
            return ApiResultArgs(await service.GetParishNotificationOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a notification to parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the send form.
        /// Request Flow: Client API POST -> ParishNotificationController.SaveParishNotification() -> IParishNotificationService.AddParishNotificationAsync() -> Database.
        /// Validation Details: ParishNotificationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishNotificationService.AddParishNotificationAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the notification.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">A vicariate or a parish is not one of the diocese's, or no parish user matches the recipients.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveParishNotification)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishNotification.SaveParishNotificationSummary, Description = DioceseSwaggerOperationDocs.ParishNotification.SaveParishNotificationDescription)]
        public async Task<IActionResult> SaveParishNotification([FromBody] ParishNotificationDTO input)
        {
            return ApiResultArgs(await service.AddParishNotificationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a notification the diocese sent to parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The cancel action of the list.
        /// Request Flow: Client API PUT -> ParishNotificationController.CancelParishNotification() -> IParishNotificationService.CancelParishNotificationAsync() -> Database.
        /// Validation Details: ParishNotificationCancelDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishNotificationService.CancelParishNotificationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier of the notification.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Cancelled.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such notification in the diocese.</response>
        /// <response code="409">The notification is already cancelled.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.CancelParishNotification)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ParishNotification.CancelParishNotificationSummary, Description = DioceseSwaggerOperationDocs.ParishNotification.CancelParishNotificationDescription)]
        public async Task<IActionResult> CancelParishNotification([FromBody] ParishNotificationCancelDTO input)
        {
            return ApiResultArgs(await service.CancelParishNotificationAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
