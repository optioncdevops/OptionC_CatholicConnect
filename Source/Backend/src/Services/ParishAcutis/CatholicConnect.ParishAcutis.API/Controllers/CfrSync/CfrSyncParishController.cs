namespace CatholicConnect.ParishAcutis.API.Controllers.CfrSync
{
    /// <summary>
    /// API controller for the Parish page of the CFR data sync of the ParishAcutis microservice (menu feature "CFR Sync - Parish"): a manual push of the parishes, mission parishes and their users to CFR with the Parish identity (entity types Parish, Mission and ParishUser).
    /// Every action needs a signed-in user with the right on the feature: Read Only may read the overview, the list and the audit, Read/Write may also run, preview and retry a sync (every POST).
    /// Service Responsibility:
    /// - ICfrSyncService applies the business rules and returns ResultArgs; the signed-in user is the one of UserContextData, never a value of the request; no secret and no password is ever returned.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.CfrSync)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.CfrSync.ParishControllerDescription)]
    public class CfrSyncParishController(ICfrSyncService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the overview of the CFR sync.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the CFR Sync page.
        /// Request Flow: Client API GET -> CfrSyncParishController.GetCfrSyncStatus() -> ICfrSyncService.GetCfrSyncStatusAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncStatusAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncStatusResult with status 200, or 401, 403, 500. Never a secret.
        /// </remarks>
        /// <returns>The overview.</returns>
        /// <response code="200">The overview.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncStatus)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncStatusSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncStatusDescription)]
        public async Task<IActionResult> GetCfrSyncStatus()
        {
            return ApiResultArgs(await service.GetCfrSyncStatusAsync(CfrSyncKind.Parish), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the entities with the status of their latest push.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> CfrSyncParishController.GetCfrSyncList() -> ICfrSyncService.GetCfrSyncListAsync() -> Database.
        /// Validation Details: CfrSyncQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CfrSyncListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncList)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncListSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncListDescription)]
        public async Task<IActionResult> GetCfrSyncList([FromQuery] CfrSyncQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncListAsync(CfrSyncKind.Parish, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the audit history of one entity, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history of a row on the CFR Sync page.
        /// Request Flow: Client API GET -> CfrSyncParishController.GetCfrSyncAudit() -> ICfrSyncService.GetCfrSyncAuditAsync() -> Database.
        /// Validation Details: CfrSyncAuditQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncAuditAsync().
        /// Response Details: Standard ResultArgs holding a list of CfrSyncAuditResult with status 200, or 400, 401, 403, 500. Never a password.
        /// </remarks>
        /// <param name="query">The entity type and id.</param>
        /// <returns>The audit rows.</returns>
        /// <response code="200">The audit rows.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncAudit)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncAuditSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncAuditDescription)]
        public async Task<IActionResult> GetCfrSyncAudit([FromQuery] CfrSyncAuditQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncAuditAsync(CfrSyncKind.Parish, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the history of every push to CFR, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history page of the CFR Sync page (organizations and users, status, outcome, reason and time).
        /// Request Flow: Client API GET -> CfrSyncParishController.GetCfrSyncHistory() -> ICfrSyncService.GetCfrSyncHistoryAsync() -> Database.
        /// Validation Details: CfrSyncHistoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncHistoryAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CfrSyncAuditResult with status 200, or 400, 401, 403, 500. Never a password.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncHistory)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncHistorySummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.GetCfrSyncHistoryDescription)]
        public async Task<IActionResult> GetCfrSyncHistory([FromQuery] CfrSyncHistoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncHistoryAsync(CfrSyncKind.Parish, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Pushes one bounded batch of entities of the kind to CFR, or previews it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Sync now" button; the page calls again with the cursor and the run id of the answer until nothing remains.
        /// Request Flow: Client API POST -> CfrSyncParishController.RunCfrSync() -> ICfrSyncService.RunCfrSyncAsync() -> Database and CFR.
        /// Validation Details: CfrSyncRunDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature (a dry run included).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.RunCfrSyncAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncRunResult with status 200 (also when rows failed: they are in the rows), or 400, 401, 403, 412, 500.
        /// </remarks>
        /// <param name="input">The scope, the options and the cursor.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">The batch was processed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="412">CFR is not configured.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.RunCfrSync)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.RunCfrSyncSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.RunCfrSyncDescription)]
        public async Task<IActionResult> RunCfrSync([FromBody] CfrSyncRunDTO input, CancellationToken cancellationToken = default)
        {
            return ApiResultArgs(await service.RunCfrSyncAsync(CfrSyncKind.Parish, input, cancellationToken), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Pushes one entity to CFR again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry icon of a failed or skipped row.
        /// Request Flow: Client API POST -> CfrSyncParishController.RetryCfrSyncRow() -> ICfrSyncService.RetryCfrSyncRowAsync() -> Database and CFR.
        /// Validation Details: CfrSyncRetryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.RetryCfrSyncRowAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncRunResult with status 200, or 400, 401, 403, 404, 412, 500.
        /// </remarks>
        /// <param name="input">The entity type and id.</param>
        /// <param name="cancellationToken">Cancelled when the caller gives up; the calls to CFR are then abandoned.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">The row was pushed again.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The entity is not a row to push (unknown, or deleted).</response>
        /// <response code="412">CFR is not configured.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.RetryCfrSyncRow)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CfrSync.RetryCfrSyncRowSummary, Description = ParishAcutisSwaggerOperationDocs.CfrSync.RetryCfrSyncRowDescription)]
        public async Task<IActionResult> RetryCfrSyncRow([FromBody] CfrSyncRetryDTO input, CancellationToken cancellationToken = default)
        {
            return ApiResultArgs(await service.RetryCfrSyncRowAsync(CfrSyncKind.Parish, input, cancellationToken), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
