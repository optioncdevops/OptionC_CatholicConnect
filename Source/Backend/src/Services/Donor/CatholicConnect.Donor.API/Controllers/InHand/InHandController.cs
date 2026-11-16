namespace CatholicConnect.Donor.API.Controllers.InHand
{
    /// <summary>
    /// API controller for the in-hand donations of the Admin's organisation (legacy In Hand Cash/Gift/Check, D-A.23): the form lists, the joined
    /// members of a group, the offered items of an event and the save. Admin only; the organisation and the receiver are always the token's and
    /// the role is re-checked on the server by DonorRoleAccessFilter. A donor, group, event or category of another organisation answers 404.
    /// Service Responsibility:
    /// - IInHandService runs the in-hand procedure (and the slice A pickers) and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.InHand.ControllerDescription)]
    public class InHandController(IInHandService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the donors, groups, fund-raising events and categories of the In Hand form.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the in-hand form and the donor / group filters of Donation Details.
        /// Request Flow: Client API GET -> InHandController.GetFormData() -> IInHandService.GetFormDataAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInHandService.GetFormDataAsync().
        /// Response Details: Standard ResultArgs holding an InHandFormResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetFormData)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.InHand.GetFormDataSummary, Description = DonorSwaggerOperationDocs.InHand.GetFormDataDescription)]
        public async Task<IActionResult> GetFormData()
        {
            return ApiResultArgs(await service.GetFormDataAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the joined members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Member select.
        /// Request Flow: Client API GET -> InHandController.GetGroupMembers() -> IInHandService.GetGroupMembersAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInHandService.GetGroupMembersAsync().
        /// Response Details: Standard ResultArgs holding a list of InHandPersonResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members.</returns>
        /// <response code="200">The members.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The group is unknown, deleted or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroupMembers)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.InHand.GetGroupMembersSummary, Description = DonorSwaggerOperationDocs.InHand.GetGroupMembersDescription)]
        public async Task<IActionResult> GetGroupMembers([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.GetGroupMembersAsync(groupId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the offered items of a fund-raising event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Kind Gifts table of a gift.
        /// Request Flow: Client API GET -> InHandController.GetEventItems() -> IInHandService.GetEventItemsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInHandService.GetEventItemsAsync().
        /// Response Details: Standard ResultArgs holding a list of InHandItemResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The items.</returns>
        /// <response code="200">The items (empty: a free-text gift).</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The event is unknown, deleted, not fund-raising or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetEventItems)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.InHand.GetEventItemsSummary, Description = DonorSwaggerOperationDocs.InHand.GetEventItemsDescription)]
        public async Task<IActionResult> GetEventItems([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventItemsAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an in-hand donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the In Hand Cash/Gift/Check form.
        /// Request Flow: Client API POST -> InHandController.Create() -> IInHandService.CreateAsync() -> Database.
        /// Validation Details: InHandCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInHandService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, inHandId, donorId } with status 201 or 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The donation was recorded.</response>
        /// <response code="200">The new-donor e-mail already had an account: the donation was recorded on it.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The donor, group, member, event or category is not the organisation's.</response>
        /// <response code="422">The item lines do not fit the event, or the e-mail's account cannot be used.</response>
        /// <response code="500">Internal server error occurred; nothing was saved.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.InHand.CreateSummary, Description = DonorSwaggerOperationDocs.InHand.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] InHandCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
