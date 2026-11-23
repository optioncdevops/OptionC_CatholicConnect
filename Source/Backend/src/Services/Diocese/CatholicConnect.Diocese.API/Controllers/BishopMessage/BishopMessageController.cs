namespace CatholicConnect.Diocese.API.Controllers.BishopMessage
{
    /// <summary>
    /// API controller for the Bishop's message of the signed-in user's diocese in the Diocese microservice (menu feature "Bishop's Message").
    /// Service Responsibility:
    /// - IBishopMessageService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.BishopMessage)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.BishopMessage.ControllerDescription)]
    public class BishopMessageController(IBishopMessageService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: Client API GET -> BishopMessageController.GetMessage() -> IBishopMessageService.GetMessageAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.GetMessageAsync().
        /// Response Details: Standard ResultArgs holding a BishopMessageResult (an empty message when none is saved) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The message.</returns>
        /// <response code="200">The message.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMessage)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.GetMessageSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.GetMessageDescription)]
        public async Task<IActionResult> GetMessage()
        {
            return ApiResultArgs(await service.GetMessageAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the version history of the Bishop's message, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message History table.
        /// Request Flow: Client API GET -> BishopMessageController.GetMessageHistory() -> IBishopMessageService.GetMessageHistoryAsync() -> Database.
        /// Validation Details: BishopMessageHistoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.GetMessageHistoryAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of BishopMessageVersionRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and filters.</param>
        /// <returns>The page of versions.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMessageHistory)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.GetMessageHistorySummary, Description = DioceseSwaggerOperationDocs.BishopMessage.GetMessageHistoryDescription)]
        public async Task<IActionResult> GetMessageHistory([FromQuery] BishopMessageHistoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMessageHistoryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one saved version of the Bishop's message with its text.
        /// </summary>
        /// <remarks>
        /// Purpose: View a version and compare two versions.
        /// Request Flow: Client API GET -> BishopMessageController.GetMessageVersion() -> IBishopMessageService.GetMessageVersionAsync() -> Database.
        /// Validation Details: BishopMessageVersionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.GetMessageVersionAsync().
        /// Response Details: Standard ResultArgs holding a BishopMessageVersionResult with status 200, or 204, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The version number.</param>
        /// <returns>The version.</returns>
        /// <response code="200">The version.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMessageVersion)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.GetMessageVersionSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.GetMessageVersionDescription)]
        public async Task<IActionResult> GetMessageVersion([FromQuery] BishopMessageVersionQueryDTO query)
        {
            return ApiResultArgs(await service.GetMessageVersionAsync(query), APIHttpType.HttpGet);
        }
        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese and records a version when the text changed.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: Client API PUT -> BishopMessageController.SaveMessage() -> IBishopMessageService.SaveMessageAsync() -> Database.
        /// Validation Details: BishopMessageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.SaveMessageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveMessage)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.SaveMessageSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.SaveMessageDescription)]
        public async Task<IActionResult> SaveMessage([FromBody] BishopMessageDTO input)
        {
            return ApiResultArgs(await service.SaveMessageAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Restores a saved version of the Bishop's message as a new version.
        /// </summary>
        /// <remarks>
        /// Purpose: Restore a version from the Message History.
        /// Request Flow: Client API PUT -> BishopMessageController.RestoreMessageVersion() -> IBishopMessageService.RestoreMessageVersionAsync() -> Database.
        /// Validation Details: BishopMessageRestoreDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature, so only a role that may edit the message can restore.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBishopMessageService.RestoreMessageVersionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 204, 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The version to restore and the current version the caller saw.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Restored.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another administrator saved a newer version, or the version is already current.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.RestoreMessageVersion)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.BishopMessage.RestoreMessageVersionSummary, Description = DioceseSwaggerOperationDocs.BishopMessage.RestoreMessageVersionDescription)]
        public async Task<IActionResult> RestoreMessageVersion([FromBody] BishopMessageRestoreDTO input)
        {
            return ApiResultArgs(await service.RestoreMessageVersionAsync(input), APIHttpType.HttpPut);
        }
        #endregion PUT Methods
    }
}
