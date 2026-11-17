namespace CatholicConnect.Donor.Application.Contracts.Group
{
    /// <summary>
    /// Service contract of the signed-in donor's groups (legacy group-list, group-add, GroupInfoController).
    /// Acts as the business-logic layer between GroupController and IGroupRepository. The caller is always the user of the token.
    /// </summary>
    public interface IGroupService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the groups the caller created.
        /// </summary>
        /// <remarks>
        /// Purpose: The Created Groups tab.
        /// Request Flow: GroupController.GetCreated() -> IGroupService.GetCreatedAsync() -> IGroupRepository.GetCreatedAsync().
        /// Validation Details: GroupQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own groups.
        /// Repository Interaction: Calls IGroupRepository.GetCreatedAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetCreatedAsync(GroupQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's invitations and of the groups he joined but did not create.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Groups tab.
        /// Request Flow: GroupController.GetReferred() -> IGroupService.GetReferredAsync() -> IGroupRepository.GetReferredAsync().
        /// Validation Details: GroupQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own member rows.
        /// Repository Interaction: Calls IGroupRepository.GetReferredAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetReferredAsync(GroupQueryDTO query);

        /// <summary>
        /// Returns a group with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The members modal and the edit form.
        /// Request Flow: GroupController.GetById() -> IGroupService.GetByIdAsync() -> IGroupRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A caller who is not invited to or joined the group is NotFound.
        /// Repository Interaction: Calls IGroupRepository.GetByIdAsync().
        /// Response Details: ResultArgs with the group, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the group.</returns>
        Task<ResultArgs> GetByIdAsync(int groupId);

        /// <summary>
        /// Returns the pending invitations of e-mails without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Invitations of the edit form.
        /// Request Flow: GroupController.GetPendingInvitations() -> IGroupService.GetPendingInvitationsAsync() -> IGroupRepository.GetPendingInvitationsAsync().
        /// Validation Details: None.
        /// Business Logic: Only for a group admin.
        /// Repository Interaction: Calls IGroupRepository.GetPendingInvitationsAsync().
        /// Response Details: ResultArgs with the invitations, NotFound, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the invitations.</returns>
        Task<ResultArgs> GetPendingInvitationsAsync(int groupId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a group with the caller as its creator and admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Group.
        /// Request Flow: GroupController.Create() -> IGroupService.CreateAsync() -> IGroupRepository.CreateAsync().
        /// Validation Details: GroupCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure.
        /// Repository Interaction: Calls IGroupRepository.CreateAsync().
        /// Response Details: ResultArgs with Created or InternalServerError.
        /// </remarks>
        /// <param name="input">The type, name and purpose.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(GroupCreateDTO input);

        /// <summary>
        /// Invites e-mails to a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite of the edit form.
        /// Request Flow: GroupController.Invite() -> IGroupService.InviteAsync() -> IGroupRepository.InviteAsync().
        /// Validation Details: GroupInviteDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IGroupRepository.InviteAsync().
        /// Response Details: ResultArgs with Success, Conflict, NotFound, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The group and the e-mails.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> InviteAsync(GroupInviteDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name and purpose of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the edit form.
        /// Request Flow: GroupController.Update() -> IGroupService.UpdateAsync() -> IGroupRepository.UpdateAsync().
        /// Validation Details: GroupUpdateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IGroupRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="input">The group, name and purpose.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(GroupUpdateDTO input);

        /// <summary>
        /// Saves the admin flag and relation type of members of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The members table of the edit form.
        /// Request Flow: GroupController.UpdateMembers() -> IGroupService.UpdateMembersAsync() -> IGroupRepository.UpdateMembersAsync().
        /// Validation Details: GroupMembersDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IGroupRepository.UpdateMembersAsync().
        /// Response Details: ResultArgs with Success, NotFound, Forbidden, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The group and the rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMembersAsync(GroupMembersDTO input);

        /// <summary>
        /// Answers the caller's own invitation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Referred Groups.
        /// Request Flow: GroupController.Respond() -> IGroupService.RespondAsync() -> IGroupRepository.RespondAsync().
        /// Validation Details: GroupRespondDTOValidator ran before the action.
        /// Business Logic: Only the caller's own open invitation.
        /// Repository Interaction: Calls IGroupRepository.RespondAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The group and the answer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RespondAsync(GroupRespondDTO input);

        /// <summary>
        /// Leaves a group the caller joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Exit.
        /// Request Flow: GroupController.Exit() -> IGroupService.ExitAsync() -> IGroupRepository.ExitAsync().
        /// Validation Details: GroupIdDTOValidator ran before the action.
        /// Business Logic: Only the caller's own joined row.
        /// Repository Interaction: Calls IGroupRepository.ExitAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ExitAsync(GroupIdDTO input);

        /// <summary>
        /// Marks the caller's own invitation as read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening an invitation of Referred Groups.
        /// Request Flow: GroupController.MarkRead() -> IGroupService.MarkReadAsync() -> IGroupRepository.MarkReadAsync().
        /// Validation Details: GroupIdDTOValidator ran before the action.
        /// Business Logic: Only the caller's own open invitation.
        /// Repository Interaction: Calls IGroupRepository.MarkReadAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkReadAsync(GroupIdDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a group.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Created Groups.
        /// Request Flow: GroupController.Delete() -> IGroupService.DeleteAsync() -> IGroupRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: The creator or a group admin only.
        /// Repository Interaction: Calls IGroupRepository.DeleteAsync().
        /// Response Details: ResultArgs with Success, NotFound, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int groupId);

        /// <summary>
        /// Removes a member from a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a member row of the edit form.
        /// Request Flow: GroupController.RemoveMember() -> IGroupService.RemoveMemberAsync() -> IGroupRepository.RemoveMemberAsync().
        /// Validation Details: None.
        /// Business Logic: Not the caller and not the creator.
        /// Repository Interaction: Calls IGroupRepository.RemoveMemberAsync().
        /// Response Details: ResultArgs with Success, NotFound, Forbidden, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveMemberAsync(int groupId, int memberId);

        /// <summary>
        /// Deletes a pending invitation of an e-mail without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a pending invitation of the edit form.
        /// Request Flow: GroupController.DeletePendingInvitation() -> IGroupService.DeletePendingInvitationAsync() -> IGroupRepository.DeletePendingInvitationAsync().
        /// Validation Details: None.
        /// Business Logic: A group admin only; both rows are deleted.
        /// Repository Interaction: Calls IGroupRepository.DeletePendingInvitationAsync().
        /// Response Details: ResultArgs with Success, NotFound, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePendingInvitationAsync(int groupId, int invitationId);

        #endregion DELETE Methods
    }
}
