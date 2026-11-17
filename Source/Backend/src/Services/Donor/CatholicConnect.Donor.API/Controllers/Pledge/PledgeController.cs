namespace CatholicConnect.Donor.API.Controllers.Pledge
{
    /// <summary>
    /// API controller for the pledges of the Admin's organisation (legacy Pledges, Pledge Status and Confirm Donation; D-A.24): the pledges list,
    /// the pledge status per item, the confirmation page and the confirmation. Admin only; the organisation is always the token's and the role is
    /// re-checked on the server by DonorRoleAccessFilter. An event, donor or pledge of another organisation answers 404.
    /// Service Responsibility:
    /// - IPledgeService runs the Admin actions of the pledge procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Pledge.ControllerDescription)]
    public class PledgeController(IPledgeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open item pledges and unpaid money pledges of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab.
        /// Request Flow: Client API GET -> PledgeController.GetList() -> IPledgeService.GetListAsync() -> Database.
        /// Validation Details: PledgeQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPledgeService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PledgeResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging, sort (event, donor, date) and the filters.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Pledge.GetListSummary, Description = DonorSwaggerOperationDocs.Pledge.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] PledgeQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pledge status per item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledge Status tab.
        /// Request Flow: Client API GET -> PledgeController.GetStatus() -> IPledgeService.GetStatusAsync() -> Database.
        /// Validation Details: PledgeStatusQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPledgeService.GetStatusAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PledgeStatusResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging and the event filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetStatus)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Pledge.GetStatusSummary, Description = DonorSwaggerOperationDocs.Pledge.GetStatusDescription)]
        public async Task<IActionResult> GetStatus([FromQuery] PledgeStatusQueryDTO query)
        {
            return ApiResultArgs(await service.GetStatusAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Confirm Donation page of one donor and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm Donation page.
        /// Request Flow: Client API GET -> PledgeController.GetConfirmation() -> IPledgeService.GetConfirmationAsync() -> Database.
        /// Validation Details: PledgeConfirmationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPledgeService.GetConfirmationAsync().
        /// Response Details: Standard ResultArgs holding a PledgeConfirmationResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="query">The donor, the event and the donor type.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The donor has no open pledge of that type on an event of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetConfirmation)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Pledge.GetConfirmationSummary, Description = DonorSwaggerOperationDocs.Pledge.GetConfirmationDescription)]
        public async Task<IActionResult> GetConfirmation([FromQuery] PledgeConfirmationQueryDTO query)
        {
            return ApiResultArgs(await service.GetConfirmationAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the received quantities of open pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm of the Confirm Donation page.
        /// Request Flow: Client API POST -> PledgeController.Confirm() -> IPledgeService.ConfirmAsync() -> Database.
        /// Validation Details: PledgeConfirmDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPledgeService.ConfirmAsync().
        /// Response Details: Standard ResultArgs holding { outcome, eventId, receiptCount, closedCount } with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event and the received rows.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">A pledge is not an open pledge of that event of the organisation.</response>
        /// <response code="422">A receiver is not an Admin of the organisation.</response>
        /// <response code="500">Internal server error occurred; nothing was saved.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Confirm)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Pledge.ConfirmSummary, Description = DonorSwaggerOperationDocs.Pledge.ConfirmDescription)]
        public async Task<IActionResult> Confirm([FromBody] PledgeConfirmDTO input)
        {
            return ApiResultArgs(await service.ConfirmAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
