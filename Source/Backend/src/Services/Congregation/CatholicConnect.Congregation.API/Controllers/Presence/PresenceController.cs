namespace CatholicConnect.Congregation.API.Controllers.Presence
{
    /// <summary>
    /// API controller of the presences (dioceses) of the Congregation portal, read only (the diocese owns them). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by FeatureAccessFilter; the scope comes from the token.
    /// Service Responsibility:
    /// - IPresenceService returns the presences in scope as ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Dioceses)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Presence.ControllerDescription)]
    public class PresenceController(IPresenceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the dioceses where the congregation is present, within the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page and the diocese drop-down of every module of the portal, so it is guarded by the Dashboard feature every role holds (a Local Superior has no Dioceses page).
        /// Request Flow: Client API GET -> PresenceController.GetPresences() -> IPresenceService.GetPresenceListAsync() -> Database.
        /// Validation Details: PresenceQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPresenceService.GetPresenceListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PresenceListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(CongregationFeature.Dashboard)]
        [ActionName(ApiActionName.Congregation.GetPresences)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Presence.GetPresencesSummary, Description = CongregationSwaggerOperationDocs.Presence.GetPresencesDescription)]
        public async Task<IActionResult> GetPresences([FromQuery] PresenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetPresenceListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one presence within the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The presence card of the Dioceses page.
        /// Request Flow: Client API GET -> PresenceController.GetPresence() -> IPresenceService.GetPresenceByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPresenceService.GetPresenceByIdAsync().
        /// Response Details: Standard ResultArgs holding a PresenceResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence.</returns>
        /// <response code="200">The presence.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such presence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetPresence)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Presence.GetPresenceSummary, Description = CongregationSwaggerOperationDocs.Presence.GetPresenceDescription)]
        public async Task<IActionResult> GetPresence([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetPresenceByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
