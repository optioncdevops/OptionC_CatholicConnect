namespace CatholicConnect.Donor.API.Controllers.Commitment
{
    /// <summary>
    /// API controller for the signed-in donor's pledges (legacy My Commitments and the in-kind panel of Make Donation; D-A.28, D-A.32): his open
    /// item pledges and unpaid money pledges, the events he can pledge to, the pledge form of an event, the save and the delete. Donor only; the
    /// donor is always the token's user and the role is re-checked on the server by DonorRoleAccessFilter. Another donor's pledge answers 404.
    /// Service Responsibility:
    /// - ICommitmentService runs the donor actions of the pledge procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Commitment.ControllerDescription)]
    public class CommitmentController(ICommitmentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's open item pledges and unpaid money pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: My Commitments.
        /// Request Flow: Client API GET -> CommitmentController.GetMine() -> ICommitmentService.GetMineAsync() -> Database.
        /// Validation Details: CommitmentQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommitmentService.GetMineAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CommitmentResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging and sort (date, event).</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetMine)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Commitment.GetMineSummary, Description = DonorSwaggerOperationDocs.Commitment.GetMineDescription)]
        public async Task<IActionResult> GetMine([FromQuery] CommitmentQueryDTO query)
        {
            return ApiResultArgs(await service.GetMineAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the fund-raising, not-deleted events of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of the pledge page.
        /// Request Flow: Client API GET -> CommitmentController.GetEventPicker() -> ICommitmentService.GetEventPickerAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommitmentService.GetEventPickerAsync().
        /// Response Details: Standard ResultArgs holding a list of CommitmentEventResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetEventPicker)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Commitment.GetEventPickerSummary, Description = DonorSwaggerOperationDocs.Commitment.GetEventPickerDescription)]
        public async Task<IActionResult> GetEventPicker()
        {
            return ApiResultArgs(await service.GetEventPickerAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pledge form of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: The item grid of the pledge page.
        /// Request Flow: Client API GET -> CommitmentController.GetPledgeForm() -> ICommitmentService.GetPledgeFormAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommitmentService.GetPledgeFormAsync().
        /// Response Details: Standard ResultArgs holding a PledgeFormResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event is not a fund-raising, not-deleted event of one of the caller's organisations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPledgeForm)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Commitment.GetPledgeFormSummary, Description = DonorSwaggerOperationDocs.Commitment.GetPledgeFormDescription)]
        public async Task<IActionResult> GetPledgeForm([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetPledgeFormAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the caller's pledges of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Commitment of the pledge page.
        /// Request Flow: Client API PUT -> CommitmentController.SavePledges() -> ICommitmentService.SavePledgesAsync() -> Database.
        /// Validation Details: PledgeSaveDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommitmentService.SavePledgesAsync().
        /// Response Details: Standard ResultArgs holding { outcome, eventId, savedCount, removedCount } with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event, the donor type, the group and the lines.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event or the group is not one the caller can pledge with.</response>
        /// <response code="422">An item is not an offered item of the event.</response>
        /// <response code="500">Internal server error occurred; nothing was saved.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SavePledges)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Commitment.SavePledgesSummary, Description = DonorSwaggerOperationDocs.Commitment.SavePledgesDescription)]
        public async Task<IActionResult> SavePledges([FromBody] PledgeSaveDTO input)
        {
            return ApiResultArgs(await service.SavePledgesAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's own pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Commitments.
        /// Request Flow: Client API DELETE -> CommitmentController.DeleteMine() -> ICommitmentService.DeleteMineAsync() -> Database.
        /// Validation Details: CommitmentDeleteDTOValidator runs before the action (exactly one of commitmentId and donationId).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommitmentService.DeleteMineAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The item pledge or the money pledge.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">Neither or both pledges were named.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Another donor's, unknown, received or already deleted pledge.</response>
        /// <response code="422">The money pledge is paid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.DeleteMine)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Commitment.DeleteMineSummary, Description = DonorSwaggerOperationDocs.Commitment.DeleteMineDescription)]
        public async Task<IActionResult> DeleteMine([FromQuery] CommitmentDeleteDTO input)
        {
            return ApiResultArgs(await service.DeleteMineAsync(input), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
