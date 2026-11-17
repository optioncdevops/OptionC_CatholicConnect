namespace CatholicConnect.Donor.Infrastructure.Interfaces.Group
{
    /// <summary>
    /// Repository interface of the signed-in donor's groups (Donor.usp_Group_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by GroupService; the caller is UserContextData.UserId and a new group's organisation
    ///   UserContextData.OrganizationId, never inputs, so a donor changes only groups he administers and answers only his own invitations.
    /// </summary>
    public interface IGroupRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the groups the caller created.
        /// </summary>
        /// <remarks>
        /// Purpose: The Created Groups tab.
        /// Request Flow: GroupService.GetCreatedAsync() -> IGroupRepository.GetCreatedAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Groups the caller created and is still a joined member of; paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<GroupSummaryResult>> GetCreatedAsync(GroupQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's invitations and of the groups he joined but did not create.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Groups tab.
        /// Request Flow: GroupService.GetReferredAsync() -> IGroupRepository.GetReferredAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The caller's own member rows; paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Six, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<GroupSummaryResult>> GetReferredAsync(GroupQueryDTO query);

        /// <summary>
        /// Returns a group with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The members modal and the edit form.
        /// Request Flow: GroupService.GetByIdAsync() -> IGroupRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only for a caller invited to or joined the group.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Four, two result sets.
        /// Response Details: The group, or null when the caller is not a member.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The group, or null.</returns>
        Task<GroupResult?> GetByIdAsync(int groupId);

        /// <summary>
        /// Returns the pending invitations of e-mails without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Invitations of the edit form.
        /// Request Flow: GroupService.GetPendingInvitationsAsync() -> IGroupRepository.GetPendingInvitationsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only for a group admin.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Twelve, two result sets.
        /// Response Details: The outcome and the invitations.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome and the invitations.</returns>
        Task<GroupInvitationListResult> GetPendingInvitationsAsync(int groupId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a group with the caller as its creator and admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Group.
        /// Request Flow: GroupService.CreateAsync() -> IGroupRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; GroupCreateDTOValidator ran before the action.
        /// Business Logic: The organisation of the token is stored on the group.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The type, name and purpose.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> CreateAsync(GroupCreateDTO input);

        /// <summary>
        /// Invites e-mails to a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite of the edit form.
        /// Request Flow: GroupService.InviteAsync() -> IGroupRepository.InviteAsync() -> SQL Server.
        /// Validation Details: None; GroupInviteDTOValidator ran before the action.
        /// Business Logic: The e-mails travel as the table type Donor.GroupMemberList.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Seven, two result sets.
        /// Response Details: The outcome, the counts and the e-mails already invited or joined.
        /// </remarks>
        /// <param name="input">The group and the e-mails.</param>
        /// <returns>The outcome.</returns>
        Task<GroupInviteResult> InviteAsync(GroupInviteDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name and purpose of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the edit form.
        /// Request Flow: GroupService.UpdateAsync() -> IGroupRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; GroupUpdateDTOValidator ran before the action.
        /// Business Logic: The procedure checks the caller is a group admin.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group, name and purpose.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> UpdateAsync(GroupUpdateDTO input);

        /// <summary>
        /// Saves the admin flag and relation type of members of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The members table of the edit form.
        /// Request Flow: GroupService.UpdateMembersAsync() -> IGroupRepository.UpdateMembersAsync() -> SQL Server.
        /// Validation Details: None; GroupMembersDTOValidator ran before the action.
        /// Business Logic: The rows travel as the table type Donor.GroupMemberUpdateList.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Eight.
        /// Response Details: The outcome row (Outcome, RowsAffected).
        /// </remarks>
        /// <param name="input">The group and the rows.</param>
        /// <returns>The outcome.</returns>
        Task<GroupMembersSaveResult> UpdateMembersAsync(GroupMembersDTO input);

        /// <summary>
        /// Answers the caller's own invitation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Referred Groups.
        /// Request Flow: GroupService.RespondAsync() -> IGroupRepository.RespondAsync() -> SQL Server.
        /// Validation Details: None; GroupRespondDTOValidator ran before the action.
        /// Business Logic: Only the caller's own open invitation.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Nine.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group and the answer.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> RespondAsync(GroupRespondDTO input);

        /// <summary>
        /// Leaves a group the caller joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Exit of Referred Groups and Created Groups.
        /// Request Flow: GroupService.ExitAsync() -> IGroupRepository.ExitAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the caller's own joined row; a leaving admin hands admin on (legacy).
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Ten.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> ExitAsync(int groupId);

        /// <summary>
        /// Marks the caller's own invitation as read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening an invitation of Referred Groups (legacy UpdateReadInvitation).
        /// Request Flow: GroupService.MarkReadAsync() -> IGroupRepository.MarkReadAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the caller's own open invitation.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Fourteen.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> MarkReadAsync(int groupId);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a group (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Created Groups.
        /// Request Flow: GroupService.DeleteAsync() -> IGroupRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the caller is the creator or a group admin.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Three.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> DeleteAsync(int groupId);

        /// <summary>
        /// Removes a member from a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a member row of the edit form.
        /// Request Flow: GroupService.RemoveMemberAsync() -> IGroupRepository.RemoveMemberAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Not the caller and not the creator.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> RemoveMemberAsync(int groupId, int memberId);

        /// <summary>
        /// Deletes a pending invitation of an e-mail without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a pending invitation of the edit form.
        /// Request Flow: GroupService.DeletePendingInvitationAsync() -> IGroupRepository.DeletePendingInvitationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Both the invitation and its placeholder member are deleted.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId DefaultNumber.Thirteen.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>The outcome.</returns>
        Task<GroupSaveResult> DeletePendingInvitationAsync(int groupId, int invitationId);

        #endregion DELETE Methods
    }
}
