namespace CatholicConnect.Event.API.Controllers.Invitation
{
    /// <summary>
    /// API controller for the promotion of an event: the share links of the Marketing page and the e-mail invitations of the Send Invitations page, for an event of
    /// the signed-in user's parish. Every action needs a signed-in user with the right on the Events feature (the legacy Promotions menu of an event): Read Only
    /// may read, Read/Write may also send.
    /// Service Responsibility:
    /// - IInvitationService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Events)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Invitation.ControllerDescription)]
    public class InvitationController(IInvitationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitation recipients of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The invitation history of the Send Invitations page.
        /// Request Flow: Client API GET -> InvitationController.GetInvitations() -> IInvitationService.GetInvitationListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInvitationService.GetInvitationListAsync().
        /// Response Details: Standard ResultArgs holding an EventContentPage of InvitationResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetInvitations)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Invitation.GetInvitationsSummary, Description = EventSwaggerOperationDocs.Invitation.GetInvitationsDescription)]
        public async Task<IActionResult> GetInvitations([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetInvitationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the share links of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Marketing page (copy the registration link, share on Facebook or Twitter).
        /// Request Flow: Client API GET -> InvitationController.GetShareLinks() -> IInvitationService.GetShareLinksAsync() -> Database and settings.
        /// Validation Details: FeatureAccessFilter checks the right on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInvitationService.GetShareLinksAsync().
        /// Response Details: Standard ResultArgs holding a ShareLinksResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The links.</returns>
        /// <response code="200">The links.</response>
        /// <response code="403">No right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred (also when EventPortal:PublicBaseUrl is not set).</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetShareLinks)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Invitation.GetShareLinksSummary, Description = EventSwaggerOperationDocs.Invitation.GetShareLinksDescription)]
        public async Task<IActionResult> GetShareLinks([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetShareLinksAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an invitation of an event and sends its mails when mail sending is on.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Invitation button.
        /// Request Flow: Client API POST -> InvitationController.SendInvitation() -> IInvitationService.SendInvitationAsync() -> Database and the shared mail service.
        /// Validation Details: InvitationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Events feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInvitationService.SendInvitationAsync().
        /// Response Details: Standard ResultArgs holding an InvitationSendResult with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The invitation.</param>
        /// <returns>The invitation and the counts of recipients and mails sent.</returns>
        /// <response code="201">Saved (the message says whether the mails were sent).</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Events feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">A recipient is already invited or the event is Completed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SendInvitation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Invitation.SendInvitationSummary, Description = EventSwaggerOperationDocs.Invitation.SendInvitationDescription)]
        public async Task<IActionResult> SendInvitation([FromQuery] int eventId, [FromBody] InvitationDTO input)
        {
            return ApiResultArgs(await service.SendInvitationAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
