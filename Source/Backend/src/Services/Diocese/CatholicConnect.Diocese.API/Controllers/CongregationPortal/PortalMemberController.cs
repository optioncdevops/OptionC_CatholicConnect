namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the members of the Congregation portal (Religious Congregations RC7, decision RC18: the congregation owns the person record). Every action needs a
    /// Congregation token and an active congregation account, checked fresh by CongregationAccessFilter; the scope comes from the token. A Local Superior reads and updates
    /// the current residents of the house; adding, deleting and transferring a member is a Provincial's (403 for a Local Superior).
    /// Service Responsibility:
    /// - IPortalMemberService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalMember.ControllerDescription)]
    public class PortalMemberController(IPortalMemberService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members page of the portal.
        /// Request Flow: Client API GET -> PortalMemberController.GetMembers() -> IPortalMemberService.GetMemberListAsync() -> Database.
        /// Validation Details: PortalMemberQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.GetMemberListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalMemberListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence, house and status values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.GetMembersSummary, Description = DioceseSwaggerOperationDocs.PortalMember.GetMembersDescription)]
        public async Task<IActionResult> GetMembers([FromQuery] PortalMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetMemberListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member with the religious person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Details page and the member form.
        /// Request Flow: Client API GET -> PortalMemberController.GetMember() -> IPortalMemberService.GetMemberByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.GetMemberByIdAsync().
        /// Response Details: Standard ResultArgs holding a PortalMemberResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The member.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.GetMemberSummary, Description = DioceseSwaggerOperationDocs.PortalMember.GetMemberDescription)]
        public async Task<IActionResult> GetMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the moves of a member between dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer history of the Member Details page.
        /// Request Flow: Client API GET -> PortalMemberController.GetTransferHistory() -> IPortalMemberService.GetTransferHistoryAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.GetTransferHistoryAsync().
        /// Response Details: Standard ResultArgs holding the moves with status 200, or 401, 500.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The moves, newest first.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTransferHistory)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.GetTransferHistorySummary, Description = DioceseSwaggerOperationDocs.PortalMember.GetTransferHistoryDescription)]
        public async Task<IActionResult> GetTransferHistory([FromQuery] int memberId)
        {
            return ApiResultArgs(await service.GetTransferHistoryAsync(memberId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member: creates the religious person in the presence's diocese and the membership.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Member form of the portal.
        /// Request Flow: Client API POST -> PortalMemberController.SaveMember() -> IPortalMemberService.AddMemberAsync() -> Database.
        /// Validation Details: PortalMemberDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.AddMemberAsync().
        /// Response Details: Standard ResultArgs holding the new member id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">The presence is not in scope.</response>
        /// <response code="409">The e-mail is used by another religious person.</response>
        /// <response code="422">The kind does not match the congregation, or the diocese profile is incomplete.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMember)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.SaveMemberSummary, Description = DioceseSwaggerOperationDocs.PortalMember.SaveMemberDescription)]
        public async Task<IActionResult> SaveMember([FromBody] PortalMemberDTO input)
        {
            return ApiResultArgs(await service.AddMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Member form (a Local Superior: the current residents).
        /// Request Flow: Client API PUT -> PortalMemberController.UpdateMember() -> IPortalMemberService.UpdateMemberAsync() -> Database.
        /// Validation Details: PortalMemberUpdateDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.UpdateMemberAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="409">The e-mail is used by another religious person.</response>
        /// <response code="422">The kind does not match the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.UpdateMemberSummary, Description = DioceseSwaggerOperationDocs.PortalMember.UpdateMemberDescription)]
        public async Task<IActionResult> UpdateMember([FromBody] PortalMemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMemberAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Moves a member to the congregation's presence in another diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer dialog of the Member Details page.
        /// Request Flow: Client API PUT -> PortalMemberController.TransferMember() -> IPortalMemberService.TransferMemberAsync() -> Database.
        /// Validation Details: PortalMemberTransferDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.TransferMemberAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Transferred.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="409">The member is already in the diocese.</response>
        /// <response code="422">The target is not a present diocese in scope, or the member is a pastor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.TransferMember)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.TransferMemberSummary, Description = DioceseSwaggerOperationDocs.PortalMember.TransferMemberDescription)]
        public async Task<IActionResult> TransferMember([FromBody] PortalMemberTransferDTO input)
        {
            return ApiResultArgs(await service.TransferMemberAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members page.
        /// Request Flow: Client API DELETE -> PortalMemberController.DeleteMember() -> IPortalMemberService.DeleteMemberAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalMemberService.DeleteMemberAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMember)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalMember.DeleteMemberSummary, Description = DioceseSwaggerOperationDocs.PortalMember.DeleteMemberDescription)]
        public async Task<IActionResult> DeleteMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
