namespace CatholicConnect.Donor.API.Controllers.Membership
{
    /// <summary>
    /// API controller for the signed-in donor's organisation view (legacy org-view: Referred Organization, Invited Organization, Join / Reject).
    /// Donor only; the donor is always the user of the token and the role is re-checked on the server by DonorRoleAccessFilter. An invitation
    /// that is not the caller's own answers 404.
    /// Service Responsibility:
    /// - IMembershipService runs the membership procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Membership.ControllerDescription)]
    public class MembershipController(IMembershipService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's referred organisations or open invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: The two tabs of Organization Details.
        /// Request Flow: Client API GET -> MembershipController.GetList() -> IMembershipService.GetListAsync() -> Database.
        /// Validation Details: MembershipQueryDTOValidator runs before the action (status Referred or Invited).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMembershipService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MembershipResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">status (Referred, Invited), pageNumber, pageSize, search (name prefix or id), sortBy (name, id, date), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Membership.GetListSummary, Description = DonorSwaggerOperationDocs.Membership.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] MembershipQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers the caller's own invitation to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Invited Organization.
        /// Request Flow: Client API PUT -> MembershipController.Respond() -> IMembershipService.RespondAsync() -> Database.
        /// Validation Details: MembershipRespondDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMembershipService.RespondAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ membershipId, accept }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Joined or rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not an open invitation of the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Respond)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Membership.RespondSummary, Description = DonorSwaggerOperationDocs.Membership.RespondDescription)]
        public async Task<IActionResult> Respond([FromBody] MembershipRespondDTO input)
        {
            return ApiResultArgs(await service.RespondAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
