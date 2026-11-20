namespace CatholicConnect.Donor.API.Controllers.EventShare
{
    /// <summary>
    /// API controller for event sharing (legacy GetEncryptedLink, ShareEventsToEmail, GetGroupsByEvent, SaveSharedEventsViaGroup,
    /// GetSharedEventsByGroup, the Login/Index share landing and save-eventshare-treeview; D-A.12, D-A.36, D-B.4, D-B.7, PHASE.md 1.1 Q1 to Q5,
    /// Q11, Q14): social share links, e-mail shares (mail is off), Invite Donors of an Admin, group shares, Shared Events, and the share landing.
    /// Every action carries its own role (re-checked on the server by DonorRoleAccessFilter, which reads the last DonorRoleAccess of the
    /// endpoint): Donor, Donor or Admin for ShareByEmail, and none for Resolve, the one anonymous action: before sign-in the landing page must
    /// show the event and organisation names of a link, and Resolve answers only those two names (one generic answer for any link that is not
    /// valid). The Donor service has no rate limiter yet (sign-in has none either; LOG.md).
    /// Service Responsibility:
    /// - IEventShareService creates the links, shares, resolves and accepts, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.EventShare.ControllerDescription)]
    public class EventShareController(IEventShareService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's joined groups of the event's organisation where the event is not shared yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of Share Via Group.
        /// Request Flow: Client API GET -> EventShareController.GetGroups() -> IEventShareService.GetGroupsAsync() -> Database.
        /// Validation Details: EventShareKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.GetGroupsAsync().
        /// Response Details: Standard ResultArgs holding a ShareGroupPickerResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">The event (query string).</param>
        /// <returns>The picker.</returns>
        /// <response code="200">The event and the groups.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller may not share the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetGroups)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.GetGroupsSummary, Description = DonorSwaggerOperationDocs.EventShare.GetGroupsDescription)]
        public async Task<IActionResult> GetGroups([FromQuery] EventShareKeyDTO key)
        {
            return ApiResultArgs(await service.GetGroupsAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the shares in the caller's joined, subscribed groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Shared Events tab of Group Details.
        /// Request Flow: Client API GET -> EventShareController.GetGroupSharedEvents() -> IEventShareService.GetGroupSharedEventsAsync() -> Database.
        /// Validation Details: GroupSharedEventQueryDTOValidator runs before the action (paging, group).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.GetGroupSharedEventsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of GroupSharedEventResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (event name prefix), sortBy (shared, event, group), sortDescending, groupId.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetGroupSharedEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.GetGroupSharedEventsSummary, Description = DonorSwaggerOperationDocs.EventShare.GetGroupSharedEventsDescription)]
        public async Task<IActionResult> GetGroupSharedEvents([FromQuery] GroupSharedEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetGroupSharedEventsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a share link of an event for Facebook or Twitter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Facebook and Twitter rows of the share panel.
        /// Request Flow: Client API POST -> EventShareController.CreateLink() -> IEventShareService.CreateLinkAsync() -> Database.
        /// Validation Details: ShareLinkDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.CreateLinkAsync().
        /// Response Details: Standard ResultArgs holding a ShareLinkResult with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event and the channel.</param>
        /// <returns>The link.</returns>
        /// <response code="201">The link was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller may not share the event.</response>
        /// <response code="422">The event can only be shared in groups.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.CreateLink)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.CreateLinkSummary, Description = DonorSwaggerOperationDocs.EventShare.CreateLinkDescription)]
        public async Task<IActionResult> CreateLink([FromBody] ShareLinkDTO input)
        {
            return ApiResultArgs(await service.CreateLinkAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Shares an event by e-mail (a donor's share or the Admin's Invite Donors): one link per address; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Email and Invite Donors.
        /// Request Flow: Client API POST -> EventShareController.ShareByEmail() -> IEventShareService.ShareByEmailAsync() -> Database.
        /// Validation Details: ShareEmailDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.ShareByEmailAsync().
        /// Response Details: Standard ResultArgs holding a ShareLinkSaveResult with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event, the addresses and the content.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The links were stored; mail is off.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither a Donor nor an Admin.</response>
        /// <response code="404">The caller may not share the event.</response>
        /// <response code="422">The event can only be shared in groups (a donor).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor, DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.ShareByEmail)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.ShareByEmailSummary, Description = DonorSwaggerOperationDocs.EventShare.ShareByEmailDescription)]
        public async Task<IActionResult> ShareByEmail([FromBody] ShareEmailDTO input)
        {
            return ApiResultArgs(await service.ShareByEmailAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Shares an event in groups of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Group.
        /// Request Flow: Client API POST -> EventShareController.ShareToGroups() -> IEventShareService.ShareToGroupsAsync() -> Database.
        /// Validation Details: ShareGroupsDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.ShareToGroupsAsync().
        /// Response Details: Standard ResultArgs holding a ShareGroupsSaveResult with status 201, 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event, the groups and the description.</param>
        /// <returns>The rows.</returns>
        /// <response code="201">The event was shared in at least one group.</response>
        /// <response code="200">Every group had the event already.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event or a group is not the caller's; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.ShareToGroups)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.ShareToGroupsSummary, Description = DonorSwaggerOperationDocs.EventShare.ShareToGroupsDescription)]
        public async Task<IActionResult> ShareToGroups([FromBody] ShareGroupsDTO input)
        {
            return ApiResultArgs(await service.ShareToGroupsAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Resolves a share link to the event and organisation names. Anonymous on purpose: the landing page shows them before sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing /share/{token} before sign-in.
        /// Request Flow: Client API POST -> EventShareController.Resolve() -> IEventShareService.ResolveAsync() -> Database.
        /// Validation Details: ShareTokenDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer. The token travels in the body, never in a URL.
        /// Service Interaction: Calls IEventShareService.ResolveAsync().
        /// Response Details: Standard ResultArgs holding a ShareResolveResult with status 200, or 400, 404, 500.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>The two names.</returns>
        /// <response code="200">The event and organisation names.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="404">The link is not valid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.PublicPolicy)]
        [ActionName(ApiActionName.Donor.Resolve)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.ResolveSummary, Description = DonorSwaggerOperationDocs.EventShare.ResolveDescription)]
        public async Task<IActionResult> Resolve([FromBody] ShareTokenDTO input)
        {
            return ApiResultArgs(await service.ResolveAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Accepts a share link: records the referral and joins the event's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing after sign-in or sign-up.
        /// Request Flow: Client API POST -> EventShareController.Accept() -> IEventShareService.AcceptAsync() -> Database.
        /// Validation Details: ShareTokenDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventShareService.AcceptAsync().
        /// Response Details: Standard ResultArgs holding a ShareAcceptResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>The outcome with the event to open.</returns>
        /// <response code="200">Accepted.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or his membership of the organisation was removed.</response>
        /// <response code="404">The link is not valid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.Accept)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventShare.AcceptSummary, Description = DonorSwaggerOperationDocs.EventShare.AcceptDescription)]
        public async Task<IActionResult> Accept([FromBody] ShareTokenDTO input)
        {
            return ApiResultArgs(await service.AcceptAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
