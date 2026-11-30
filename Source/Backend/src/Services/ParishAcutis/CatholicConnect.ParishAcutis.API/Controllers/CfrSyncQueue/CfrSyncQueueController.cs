namespace CatholicConnect.ParishAcutis.API.Controllers.CfrSyncQueue
{
    /// <summary>
    /// API controller for the CFR Sync Queue page of the ParishAcutis microservice (menu feature "CFR Sync Queue"): what waits for, or was given up by, the automatic background CFR sync of the parishes.
    /// Every action needs a signed-in user with the right on the feature: Read Only may read the queue, Read/Write may also queue a parish, queue every parish not yet synced and queue a given-up row again (every POST).
    /// Service Responsibility:
    /// - ICfrSyncQueueService applies the business rules and returns ResultArgs; the signed-in user is the one of UserContextData, never a value of the request; no secret and no password is ever returned.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.CfrSyncQueue)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.ControllerDescription)]
    public class CfrSyncQueueController(ICfrSyncQueueService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync Queue page (server-side paging, search, sort and status filter).
        /// Request Flow: Client API GET -> CfrSyncQueueController.GetCfrSyncQueue() -> ICfrSyncQueueService.GetCfrSyncQueueAsync() -> Database.
        /// Validation Details: CfrSyncQueueQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncQueueService.GetCfrSyncQueueAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CfrSyncQueueResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncQueue)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.GetCfrSyncQueueSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.GetCfrSyncQueueDescription)]
        public async Task<IActionResult> GetCfrSyncQueue([FromQuery] CfrSyncQueueQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncQueueAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Queues one parish for the background CFR sync.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue button of the page.
        /// Request Flow: Client API POST -> CfrSyncQueueController.QueueCfrSyncParish() -> ICfrSyncQueueService.QueueCfrSyncParishAsync() -> Database.
        /// Validation Details: CfrSyncQueueParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncQueueService.QueueCfrSyncParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The parish.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The parish was queued.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is unknown or deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.QueueCfrSyncParish)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.QueueCfrSyncParishSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.QueueCfrSyncParishDescription)]
        public async Task<IActionResult> QueueCfrSyncParish([FromBody] CfrSyncQueueParishDTO input)
        {
            return ApiResultArgs(await service.QueueCfrSyncParishAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Queues every live parish that was never accepted by CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Queue Pending button of the page.
        /// Request Flow: Client API POST -> CfrSyncQueueController.QueueCfrSyncPending() -> ICfrSyncQueueService.QueueCfrSyncPendingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncQueueService.QueueCfrSyncPendingAsync().
        /// Response Details: Standard ResultArgs holding the number of parishes queued with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The number of parishes queued.</returns>
        /// <response code="200">The parishes were queued.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.QueueCfrSyncPending)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.QueueCfrSyncPendingSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.QueueCfrSyncPendingDescription)]
        public async Task<IActionResult> QueueCfrSyncPending()
        {
            return ApiResultArgs(await service.QueueCfrSyncPendingAsync(), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Queues a given-up row again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a given-up row.
        /// Request Flow: Client API POST -> CfrSyncQueueController.RetryCfrSyncQueueItem() -> ICfrSyncQueueService.RetryCfrSyncQueueItemAsync() -> Database.
        /// Validation Details: CfrSyncQueueRetryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncQueueService.RetryCfrSyncQueueItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The queue row.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The row is waiting again.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The row is not a given-up row.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.RetryCfrSyncQueueItem)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.RetryCfrSyncQueueItemSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSyncBacklog.RetryCfrSyncQueueItemDescription)]
        public async Task<IActionResult> RetryCfrSyncQueueItem([FromBody] CfrSyncQueueRetryDTO input)
        {
            return ApiResultArgs(await service.RetryCfrSyncQueueItemAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
