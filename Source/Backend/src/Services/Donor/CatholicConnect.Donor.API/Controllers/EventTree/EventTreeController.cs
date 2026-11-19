namespace CatholicConnect.Donor.API.Controllers.EventTree
{
    /// <summary>
    /// API controller for the referral trees of an event (legacy get-invited-event-donors, get-invited-tree, get-event-donors and get-giving-tree;
    /// D-A.37, D-B.26, PHASE.md 1.1 Q3, Q10): the Invited Tree of the signed-in donor (Donor) and the Giving Tree of the Admin's organisation
    /// (Admin). Each action carries its role, re-checked on the server by DonorRoleAccessFilter; the caller and his organisation are always those
    /// of the token; an event the caller may not see answers 404.
    /// Service Responsibility:
    /// - IEventTreeService reads the pickers and the trees and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.EventTree.ControllerDescription)]
    public class EventTreeController(IEventTreeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the events of the caller's Invited Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View (/invited-tree, menu 314).
        /// Request Flow: Client API GET -> EventTreeController.GetInvitedEvents() -> IEventTreeService.GetInvitedEventsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventTreeService.GetInvitedEventsAsync().
        /// Response Details: Standard ResultArgs holding a list of EventTreeEventResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetInvitedEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventTree.GetInvitedEventsSummary, Description = DonorSwaggerOperationDocs.EventTree.GetInvitedEventsDescription)]
        public async Task<IActionResult> GetInvitedEvents()
        {
            return ApiResultArgs(await service.GetInvitedEventsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the caller's Invited Tree of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View.
        /// Request Flow: Client API GET -> EventTreeController.GetInvitedTree() -> IEventTreeService.GetInvitedTreeAsync() -> Database.
        /// Validation Details: EventTreeKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventTreeService.GetInvitedTreeAsync().
        /// Response Details: Standard ResultArgs holding an EventTreeResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">The event (query string).</param>
        /// <returns>The tree.</returns>
        /// <response code="200">The tree.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller may not see the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetInvitedTree)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventTree.GetInvitedTreeSummary, Description = DonorSwaggerOperationDocs.EventTree.GetInvitedTreeDescription)]
        public async Task<IActionResult> GetInvitedTree([FromQuery] EventTreeKeyDTO key)
        {
            return ApiResultArgs(await service.GetInvitedTreeAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the events of the organisation's Giving Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree (/giving-tree, menu 221).
        /// Request Flow: Client API GET -> EventTreeController.GetGivingTreeEvents() -> IEventTreeService.GetGivingTreeEventsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventTreeService.GetGivingTreeEventsAsync().
        /// Response Details: Standard ResultArgs holding a list of EventTreeEventResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetGivingTreeEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventTree.GetGivingTreeEventsSummary, Description = DonorSwaggerOperationDocs.EventTree.GetGivingTreeEventsDescription)]
        public async Task<IActionResult> GetGivingTreeEvents()
        {
            return ApiResultArgs(await service.GetGivingTreeEventsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Giving Tree of an event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree.
        /// Request Flow: Client API GET -> EventTreeController.GetGivingTree() -> IEventTreeService.GetGivingTreeAsync() -> Database.
        /// Validation Details: EventTreeKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventTreeService.GetGivingTreeAsync().
        /// Response Details: Standard ResultArgs holding an EventTreeResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">The event (query string).</param>
        /// <returns>The tree.</returns>
        /// <response code="200">The tree.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is not a fund-raising, not-deleted event of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetGivingTree)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventTree.GetGivingTreeSummary, Description = DonorSwaggerOperationDocs.EventTree.GetGivingTreeDescription)]
        public async Task<IActionResult> GetGivingTree([FromQuery] EventTreeKeyDTO key)
        {
            return ApiResultArgs(await service.GetGivingTreeAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
