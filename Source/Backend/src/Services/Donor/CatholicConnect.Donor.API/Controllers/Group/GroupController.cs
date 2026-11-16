namespace CatholicConnect.Donor.API.Controllers.Group
{
    /// <summary>
    /// API controller for the signed-in donor's groups (legacy group-list, group-add): the Created and Referred lists, add, edit, members,
    /// invitations, join / reject, exit and delete. Donor only; the caller is always the user of the token and the role is re-checked on the
    /// server by DonorRoleAccessFilter. A group the caller does not belong to answers 404; a change by a member who is not a group admin 403.
    /// Service Responsibility:
    /// - IGroupService runs the group procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Group.ControllerDescription)]
    public class GroupController(IGroupService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the groups the caller created.
        /// </summary>
        /// <remarks>
        /// Purpose: The Created Groups tab.
        /// Request Flow: Client API GET -> GroupController.GetCreated() -> IGroupService.GetCreatedAsync() -> Database.
        /// Validation Details: GroupQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.GetCreatedAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of GroupSummaryResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (group name prefix), sortBy (name, created), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCreated)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.GetCreatedSummary, Description = DonorSwaggerOperationDocs.Group.GetCreatedDescription)]
        public async Task<IActionResult> GetCreated([FromQuery] GroupQueryDTO query)
        {
            return ApiResultArgs(await service.GetCreatedAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the caller's invitations and of the groups he joined but did not create.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Groups tab.
        /// Request Flow: Client API GET -> GroupController.GetReferred() -> IGroupService.GetReferredAsync() -> Database.
        /// Validation Details: GroupQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.GetReferredAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of GroupSummaryResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (group name prefix), sortBy (name, created), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetReferred)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.GetReferredSummary, Description = DonorSwaggerOperationDocs.Group.GetReferredDescription)]
        public async Task<IActionResult> GetReferred([FromQuery] GroupQueryDTO query)
        {
            return ApiResultArgs(await service.GetReferredAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a group with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The members modal and the edit form.
        /// Request Flow: Client API GET -> GroupController.GetById() -> IGroupService.GetByIdAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a GroupResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The group.</returns>
        /// <response code="200">The group.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller is not invited to or joined the group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.GetByIdSummary, Description = DonorSwaggerOperationDocs.Group.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.GetByIdAsync(groupId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the pending invitations of e-mails without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Invitations of the edit form.
        /// Request Flow: Client API GET -> GroupController.GetPendingInvitations() -> IGroupService.GetPendingInvitationsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.GetPendingInvitationsAsync().
        /// Response Details: Standard ResultArgs holding [GroupInvitationResult] with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The invitations.</returns>
        /// <response code="200">The invitations.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPendingInvitations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.GetPendingInvitationsSummary, Description = DonorSwaggerOperationDocs.Group.GetPendingInvitationsDescription)]
        public async Task<IActionResult> GetPendingInvitations([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.GetPendingInvitationsAsync(groupId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a group with the caller as its creator and admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Group.
        /// Request Flow: Client API POST -> GroupController.Create() -> IGroupService.CreateAsync() -> Database.
        /// Validation Details: GroupCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, groupId } with status 201, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">{ groupName, purpose, isFamilyGroup }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The group was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.CreateSummary, Description = DonorSwaggerOperationDocs.Group.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] GroupCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Invites e-mails to a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite of the edit form.
        /// Request Flow: Client API POST -> GroupController.Invite() -> IGroupService.InviteAsync() -> Database.
        /// Validation Details: GroupInviteDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.InviteAsync().
        /// Response Details: Standard ResultArgs holding { invited, pending, alreadyMembers } with status 200 or 409, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ groupId, emails }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Invited (some e-mails may already have been members).</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="409">Every e-mail was already invited or joined.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Invite)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.InviteSummary, Description = DonorSwaggerOperationDocs.Group.InviteDescription)]
        public async Task<IActionResult> Invite([FromBody] GroupInviteDTO input)
        {
            return ApiResultArgs(await service.InviteAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name and purpose of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the edit form.
        /// Request Flow: Client API PUT -> GroupController.Update() -> IGroupService.UpdateAsync() -> Database.
        /// Validation Details: GroupUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ groupId, groupName, purpose }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.UpdateSummary, Description = DonorSwaggerOperationDocs.Group.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] GroupUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the admin flag and relation type of members of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The members table of the edit form.
        /// Request Flow: Client API PUT -> GroupController.UpdateMembers() -> IGroupService.UpdateMembersAsync() -> Database.
        /// Validation Details: GroupMembersDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.UpdateMembersAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">{ groupId, members: [{ memberId, isGroupAdmin, relationType }] }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="422">A relation type that is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.UpdateMembers)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.UpdateMembersSummary, Description = DonorSwaggerOperationDocs.Group.UpdateMembersDescription)]
        public async Task<IActionResult> UpdateMembers([FromBody] GroupMembersDTO input)
        {
            return ApiResultArgs(await service.UpdateMembersAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Answers the caller's own invitation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Referred Groups.
        /// Request Flow: Client API PUT -> GroupController.Respond() -> IGroupService.RespondAsync() -> Database.
        /// Validation Details: GroupRespondDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.RespondAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ groupId, accept }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Joined or rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">No open invitation of the caller to the group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Respond)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.RespondSummary, Description = DonorSwaggerOperationDocs.Group.RespondDescription)]
        public async Task<IActionResult> Respond([FromBody] GroupRespondDTO input)
        {
            return ApiResultArgs(await service.RespondAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Leaves a group the caller joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Exit.
        /// Request Flow: Client API PUT -> GroupController.Exit() -> IGroupService.ExitAsync() -> Database.
        /// Validation Details: GroupIdDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.ExitAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">{ groupId }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Exited.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="422">The caller is not a joined member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Exit)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.ExitSummary, Description = DonorSwaggerOperationDocs.Group.ExitDescription)]
        public async Task<IActionResult> Exit([FromBody] GroupIdDTO input)
        {
            return ApiResultArgs(await service.ExitAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks the caller's own invitation as read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening an invitation of Referred Groups.
        /// Request Flow: Client API PUT -> GroupController.MarkRead() -> IGroupService.MarkReadAsync() -> Database.
        /// Validation Details: GroupIdDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.MarkReadAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">{ groupId }.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Marked read.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">No open invitation of the caller to the group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.MarkRead)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.MarkReadSummary, Description = DonorSwaggerOperationDocs.Group.MarkReadDescription)]
        public async Task<IActionResult> MarkRead([FromBody] GroupIdDTO input)
        {
            return ApiResultArgs(await service.MarkReadAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a group.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Created Groups.
        /// Request Flow: Client API DELETE -> GroupController.Delete() -> IGroupService.DeleteAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or neither the creator nor a group admin.</response>
        /// <response code="404">Unknown or deleted group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.DeleteSummary, Description = DonorSwaggerOperationDocs.Group.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] int groupId)
        {
            return ApiResultArgs(await service.DeleteAsync(groupId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a member from a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a member row of the edit form.
        /// Request Flow: Client API DELETE -> GroupController.RemoveMember() -> IGroupService.RemoveMemberAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.RemoveMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown group or member.</response>
        /// <response code="422">The creator, or the caller himself.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.RemoveMember)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.RemoveMemberSummary, Description = DonorSwaggerOperationDocs.Group.RemoveMemberDescription)]
        public async Task<IActionResult> RemoveMember([FromQuery] int groupId, [FromQuery] int memberId)
        {
            return ApiResultArgs(await service.RemoveMemberAsync(groupId, memberId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a pending invitation of an e-mail without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a pending invitation of the edit form.
        /// Request Flow: Client API DELETE -> GroupController.DeletePendingInvitation() -> IGroupService.DeletePendingInvitationAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGroupService.DeletePendingInvitationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor, or not a group admin.</response>
        /// <response code="404">Unknown group or invitation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.DeletePendingInvitation)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Group.DeletePendingInvitationSummary, Description = DonorSwaggerOperationDocs.Group.DeletePendingInvitationDescription)]
        public async Task<IActionResult> DeletePendingInvitation([FromQuery] int groupId, [FromQuery] int invitationId)
        {
            return ApiResultArgs(await service.DeletePendingInvitationAsync(groupId, invitationId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
