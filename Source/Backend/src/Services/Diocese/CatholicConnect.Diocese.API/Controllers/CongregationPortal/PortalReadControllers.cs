namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the dashboard of the Congregation portal (Religious Congregations RC6). Every action needs a Congregation token (a staff token is refused) and an
    /// active congregation account, checked fresh by CongregationAccessFilter.
    /// Service Responsibility:
    /// - IPortalDashboardService returns the counts in the token's scope as ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalDashboard.ControllerDescription)]
    public class PortalDashboardController(IPortalDashboardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the dashboard counts of the signed-in account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dashboard of the portal.
        /// Request Flow: Client API GET -> PortalDashboardController.GetDashboard() -> IPortalDashboardService.GetDashboardAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalDashboardService.GetDashboardAsync().
        /// Response Details: Standard ResultArgs holding a PortalDashboardResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDashboard)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalDashboard.GetDashboardSummary, Description = DioceseSwaggerOperationDocs.PortalDashboard.GetDashboardDescription)]
        public async Task<IActionResult> GetDashboard()
        {
            return ApiResultArgs(await service.GetDashboardAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }

    /// <summary>
    /// API controller of the presences (dioceses) of the Congregation portal, read only (the diocese owns them). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by CongregationAccessFilter; the scope comes from the token.
    /// Service Responsibility:
    /// - IPortalPresenceService returns the presences in scope as ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalPresence.ControllerDescription)]
    public class PortalPresenceController(IPortalPresenceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the dioceses where the congregation is present, within the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dioceses page and the diocese drop-down of every module of the portal.
        /// Request Flow: Client API GET -> PortalPresenceController.GetPresences() -> IPortalPresenceService.GetPresenceListAsync() -> Database.
        /// Validation Details: PortalPresenceQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalPresenceService.GetPresenceListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalPresenceListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPresences)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalPresence.GetPresencesSummary, Description = DioceseSwaggerOperationDocs.PortalPresence.GetPresencesDescription)]
        public async Task<IActionResult> GetPresences([FromQuery] PortalPresenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetPresenceListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one presence within the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The presence card of the Dioceses page.
        /// Request Flow: Client API GET -> PortalPresenceController.GetPresence() -> IPortalPresenceService.GetPresenceByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalPresenceService.GetPresenceByIdAsync().
        /// Response Details: Standard ResultArgs holding a PortalPresenceResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence.</returns>
        /// <response code="200">The presence.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such presence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPresence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalPresence.GetPresenceSummary, Description = DioceseSwaggerOperationDocs.PortalPresence.GetPresenceDescription)]
        public async Task<IActionResult> GetPresence([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetPresenceByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }

    /// <summary>
    /// API controller of the houses of the Congregation portal. RC6 builds the house picker (GetHouseOptions) used by the Users page; the house pages (GetHouses, GetHouse,
    /// SaveHouse, UpdateHouse, DeleteHouse) come with RC7. Every action needs a Congregation token and an active congregation account, checked fresh by CongregationAccessFilter.
    /// Service Responsibility:
    /// - IPortalHouseService returns the options in scope as ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalHouse.ControllerDescription)]
    public class PortalHouseController(IPortalHouseService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The house picker of the Users page (no presence) and the house / parish selects of the portal forms.
        /// Request Flow: Client API GET -> PortalHouseController.GetHouseOptions() -> IPortalHouseService.GetHouseOptionsAsync() -> Database.
        /// Validation Details: PortalHouseOptionQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalHouseService.GetHouseOptionsAsync().
        /// Response Details: Standard ResultArgs holding a PortalHouseOptionsResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The house types, houses and parishes.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetHouseOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalHouse.GetHouseOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalHouse.GetHouseOptionsDescription)]
        public async Task<IActionResult> GetHouseOptions([FromQuery] PortalHouseOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
