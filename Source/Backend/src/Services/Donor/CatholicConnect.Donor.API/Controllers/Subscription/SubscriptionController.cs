namespace CatholicConnect.Donor.API.Controllers.Subscription
{
    /// <summary>
    /// API controller for the signed-in donor's subscriptions (legacy subscription page): the organisations and joined groups, their history,
    /// the organisation logos and Subscribe / Unsubscribe. Donor only; the donor is always the user of the token and the role is re-checked on
    /// the server by DonorRoleAccessFilter. An organisation or group that is not the caller's own answers 404.
    /// Service Responsibility:
    /// - ISubscriptionService runs the subscription procedure, serves the logos and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Subscription.ControllerDescription)]
    public class SubscriptionController(ISubscriptionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations and joined groups with their subscription.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page.
        /// Request Flow: Client API GET -> SubscriptionController.GetList() -> ISubscriptionService.GetListAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.GetListAsync().
        /// Response Details: Standard ResultArgs holding { organizations, groups } with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.GetListSummary, Description = DonorSwaggerOperationDocs.Subscription.GetListDescription)]
        public async Task<IActionResult> GetList()
        {
            return ApiResultArgs(await service.GetListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the history of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of an organisation card.
        /// Request Flow: Client API GET -> SubscriptionController.GetOrganizationHistory() -> ISubscriptionService.GetOrganizationHistoryAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.GetOrganizationHistoryAsync().
        /// Response Details: Standard ResultArgs holding { referredBy, referredOn, joinedOn } with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The history.</returns>
        /// <response code="200">The history.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not one of the caller's organisations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetOrganizationHistory)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.GetOrganizationHistorySummary, Description = DonorSwaggerOperationDocs.Subscription.GetOrganizationHistoryDescription)]
        public async Task<IActionResult> GetOrganizationHistory([FromQuery] int organizationId)
        {
            return ApiResultArgs(await service.GetOrganizationHistoryAsync(organizationId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the history of one of the caller's groups.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of a group card.
        /// Request Flow: Client API GET -> SubscriptionController.GetGroupHistory() -> ISubscriptionService.GetGroupHistoryAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.GetGroupHistoryAsync().
        /// Response Details: Standard ResultArgs holding { referredBy, referredOn, joinedOn } with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The history.</returns>
        /// <response code="200">The history.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller has no row in the group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroupHistory)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.GetGroupHistorySummary, Description = DonorSwaggerOperationDocs.Subscription.GetGroupHistoryDescription)]
        public async Task<IActionResult> GetGroupHistory([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.GetGroupHistoryAsync(groupId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of one of the caller's organisations as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo of an organisation card; the browser never receives a path.
        /// Request Flow: Client API GET -> SubscriptionController.GetLogo() -> ISubscriptionService.GetLogoAsync() -> Database and file folder.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.GetLogoAsync().
        /// Response Details: The image file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not one of the caller's organisations, no logo, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetLogo)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.GetLogoSummary, Description = DonorSwaggerOperationDocs.Subscription.GetLogoDescription)]
        public async Task<IActionResult> GetLogo([FromQuery] int organizationId)
        {
            return ApiFileResultArgs(await service.GetLogoAsync(organizationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the caller's subscription to one of his organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of an organisation card.
        /// Request Flow: Client API PUT -> SubscriptionController.SetOrganization() -> ISubscriptionService.SetOrganizationAsync() -> Database.
        /// Validation Details: OrganizationSubscriptionDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.SetOrganizationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ organizationId, isSubscribed } (the new value).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Subscribed or unsubscribed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not one of the caller's organisations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SetOrganization)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.SetOrganizationSummary, Description = DonorSwaggerOperationDocs.Subscription.SetOrganizationDescription)]
        public async Task<IActionResult> SetOrganization([FromBody] OrganizationSubscriptionDTO input)
        {
            return ApiResultArgs(await service.SetOrganizationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the caller's subscription to a group he joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of a group card.
        /// Request Flow: Client API PUT -> SubscriptionController.SetGroup() -> ISubscriptionService.SetGroupAsync() -> Database.
        /// Validation Details: GroupSubscriptionDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISubscriptionService.SetGroupAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ groupId, isSubscribed } (the new value).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Subscribed or unsubscribed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller is not a joined member of the group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SetGroup)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Subscription.SetGroupSummary, Description = DonorSwaggerOperationDocs.Subscription.SetGroupDescription)]
        public async Task<IActionResult> SetGroup([FromBody] GroupSubscriptionDTO input)
        {
            return ApiResultArgs(await service.SetGroupAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
