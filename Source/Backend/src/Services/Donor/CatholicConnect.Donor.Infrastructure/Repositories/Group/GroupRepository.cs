namespace CatholicConnect.Donor.Infrastructure.Repositories.Group
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IGroupRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Group_Manage through IDapperHandler with the names of Params. Every call passes @UserId = UserContextData.UserId and
    ///   @OrgId = UserContextData.OrganizationId; the procedure checks the caller's own member row (group admin, invitation, joined) itself.
    /// </summary>
    public class GroupRepository(IDapperHandler dapperHandler, UserContextData userContext): IGroupRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the groups the caller created.
        /// </summary>
        /// <remarks>
        /// Purpose: The Created Groups tab.
        /// Request Flow: GroupService.GetCreatedAsync() -> GroupRepository.GetCreatedAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token and paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of GroupSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<GroupSummaryResult>> GetCreatedAsync(GroupQueryDTO query)
        {
            return await GetPageAsync(DefaultNumber.Five, query);
        }

        /// <summary>
        /// Returns one page of the caller's invitations and the groups he joined but did not create.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Groups tab.
        /// Request Flow: GroupService.GetReferredAsync() -> GroupRepository.GetReferredAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token and paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of GroupSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<GroupSummaryResult>> GetReferredAsync(GroupQueryDTO query)
        {
            return await GetPageAsync(DefaultNumber.Six, query);
        }

        /// <summary>
        /// Returns a group with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The members modal and the edit form.
        /// Request Flow: GroupService.GetByIdAsync() -> GroupRepository.GetByIdAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Result set 1 is the header (no row when the caller is not invited to or joined the group), result set 2 the members.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 4 (DefaultNumber.Four) with @GroupId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The group with its members, or null.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The group, or null.</returns>
        public async Task<GroupResult?> GetByIdAsync(int groupId)
        {
            var parameters = Scoped(DefaultNumber.Four);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var group = await dapperHandler.QueryMultipleAsync(StoredProcedure.GroupManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<GroupResult>();
                var members = await grid.ReadAsync<GroupMemberDetailResult>();
                header?.Members = [.. members];
                return header;
            }, CommandType.StoredProcedure);
            return group;
        }

        /// <summary>
        /// Returns the pending invitations of e-mails without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Invitations of the edit form.
        /// Request Flow: GroupService.GetPendingInvitationsAsync() -> GroupRepository.GetPendingInvitationsAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Result set 1 is the outcome of the access check, result set 2 the invitations.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 12 (DefaultNumber.Twelve) with @GroupId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and the invitations.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome and the invitations.</returns>
        public async Task<GroupInvitationListResult> GetPendingInvitationsAsync(int groupId)
        {
            var parameters = Scoped(DefaultNumber.Twelve);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.GroupManage, parameters, async grid => new GroupInvitationListResult { Outcome = await grid.ReadSingleAsync<int>(), Items = [.. await grid.ReadAsync<GroupInvitationResult>()] }, CommandType.StoredProcedure);
            return list;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a group with the caller as its creator and admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Group.
        /// Request Flow: GroupService.CreateAsync() -> GroupRepository.CreateAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupCreateDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the organisation of the token, the trimmed name and purpose and the type.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The type, name and purpose.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> CreateAsync(GroupCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.Group.GroupName, input.GroupName.Trim(), DbType.AnsiString, size: GroupLimits.NameMaxLength);
            parameters.Add(Params.Group.Purpose, input.Purpose.Trim(), DbType.AnsiString, size: GroupLimits.PurposeMaxLength);
            parameters.Add(Params.Group.IsFamilyGroup, input.IsFamilyGroup, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Invites e-mails to a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite of the edit form.
        /// Request Flow: GroupService.InviteAsync() -> GroupRepository.InviteAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupInviteDTOValidator ran before the action.
        /// Business Logic: The trimmed e-mails travel as the table type StoredProcedure.GroupMemberListType (not admin, no relation type: both
        /// are set afterwards with the members save).
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 7 (DefaultNumber.Seven) with @Members through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome, the counts and the e-mails already invited or joined.
        /// </remarks>
        /// <param name="input">The group and the e-mails.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupInviteResult> InviteAsync(GroupInviteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add("Email", typeof(string));
            rows.Columns.Add(nameof(GroupMemberUpdateItemDTO.IsGroupAdmin), typeof(bool));
            rows.Columns.Add(nameof(GroupMemberUpdateItemDTO.RelationType), typeof(int));
            foreach (string email in input.Emails)
            {
                rows.Rows.Add(email.Trim(), false, DBNull.Value);
            }

            var parameters = Scoped(DefaultNumber.Seven);
            parameters.Add(Params.Common.GroupId, input.GroupId, DbType.Int32);
            parameters.Add(Params.Group.Members, rows.AsTableValuedParameter(StoredProcedure.GroupMemberListType));
            var outcome = await dapperHandler.QueryMultipleAsync(StoredProcedure.GroupManage, parameters, async grid =>
            {
                var invite = await grid.ReadSingleAsync<GroupInviteResult>();
                invite.AlreadyMembers = [.. await grid.ReadAsync<string>()];
                return invite;
            }, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name and purpose of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the edit form.
        /// Request Flow: GroupService.UpdateAsync() -> GroupRepository.UpdateAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupUpdateDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token, the group and the trimmed name and purpose.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group, name and purpose.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> UpdateAsync(GroupUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Two);
            parameters.Add(Params.Common.GroupId, input.GroupId, DbType.Int32);
            parameters.Add(Params.Group.GroupName, input.GroupName.Trim(), DbType.AnsiString, size: GroupLimits.NameMaxLength);
            parameters.Add(Params.Group.Purpose, input.Purpose.Trim(), DbType.AnsiString, size: GroupLimits.PurposeMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the admin flag and relation type of members of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The members table of the edit form.
        /// Request Flow: GroupService.UpdateMembersAsync() -> GroupRepository.UpdateMembersAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupMembersDTOValidator ran before the action.
        /// Business Logic: The rows travel as the table type StoredProcedure.GroupMemberUpdateListType.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 8 (DefaultNumber.Eight) with @MemberUpdates.
        /// Response Details: The outcome row (Outcome, RowsAffected).
        /// </remarks>
        /// <param name="input">The group and the rows.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupMembersSaveResult> UpdateMembersAsync(GroupMembersDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add(nameof(GroupMemberUpdateItemDTO.MemberId), typeof(int));
            rows.Columns.Add(nameof(GroupMemberUpdateItemDTO.IsGroupAdmin), typeof(bool));
            rows.Columns.Add(nameof(GroupMemberUpdateItemDTO.RelationType), typeof(int));
            foreach (var member in input.Members)
            {
                rows.Rows.Add(member.MemberId, member.IsGroupAdmin, (object?)member.RelationType ?? DBNull.Value);
            }

            var parameters = Scoped(DefaultNumber.Eight);
            parameters.Add(Params.Common.GroupId, input.GroupId, DbType.Int32);
            parameters.Add(Params.Group.MemberUpdates, rows.AsTableValuedParameter(StoredProcedure.GroupMemberUpdateListType));
            var outcome = await dapperHandler.QuerySingleAsync<GroupMembersSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Answers the caller's own invitation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Referred Groups.
        /// Request Flow: GroupService.RespondAsync() -> GroupRepository.RespondAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None; GroupRespondDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token, the group and the answer.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 9 (DefaultNumber.Nine) with @Accept.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group and the answer.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> RespondAsync(GroupRespondDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Nine);
            parameters.Add(Params.Common.GroupId, input.GroupId, DbType.Int32);
            parameters.Add(Params.Common.Accept, input.Accept, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Leaves a group the caller joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Exit.
        /// Request Flow: GroupService.ExitAsync() -> GroupRepository.ExitAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the group.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 10 (DefaultNumber.Ten).
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> ExitAsync(int groupId)
        {
            return await GroupActionAsync(DefaultNumber.Ten, groupId);
        }

        /// <summary>
        /// Marks the caller's own invitation as read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening an invitation of Referred Groups.
        /// Request Flow: GroupService.MarkReadAsync() -> GroupRepository.MarkReadAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the group.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 14 (DefaultNumber.Fourteen).
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> MarkReadAsync(int groupId)
        {
            return await GroupActionAsync(DefaultNumber.Fourteen, groupId);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a group (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Created Groups.
        /// Request Flow: GroupService.DeleteAsync() -> GroupRepository.DeleteAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the group.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> DeleteAsync(int groupId)
        {
            return await GroupActionAsync(DefaultNumber.Three, groupId);
        }

        /// <summary>
        /// Removes a member from a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a member row of the edit form.
        /// Request Flow: GroupService.RemoveMemberAsync() -> GroupRepository.RemoveMemberAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token, the group and the member row.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 11 (DefaultNumber.Eleven) with @MemberId.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> RemoveMemberAsync(int groupId, int memberId)
        {
            var parameters = Scoped(DefaultNumber.Eleven);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            parameters.Add(Params.Group.MemberId, memberId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes a pending invitation of an e-mail without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a pending invitation of the edit form.
        /// Request Flow: GroupService.DeletePendingInvitationAsync() -> GroupRepository.DeletePendingInvitationAsync() -> Donor.usp_Group_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token, the group and the invitation.
        /// Repository Interaction: Donor.usp_Group_Manage ActionId 13 (DefaultNumber.Thirteen) with @InvitationId.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>The outcome.</returns>
        public async Task<GroupSaveResult> DeletePendingInvitationAsync(int groupId, int invitationId)
        {
            var parameters = Scoped(DefaultNumber.Thirteen);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            parameters.Add(Params.Group.InvitationId, invitationId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the scope of the token (the caller and the organisation).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Runs a write that names only the group and answers the outcome row.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        private async Task<GroupSaveResult> GroupActionAsync(DefaultNumber action, int groupId)
        {
            var parameters = Scoped(action);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<GroupSaveResult>(StoredProcedure.GroupManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads one page of a group list (ActionId 5 or 6) and its total count.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        private async Task<PagedResult<GroupSummaryResult>> GetPageAsync(DefaultNumber action, GroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(action);
            OrganizationRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GroupManage, parameters, async grid => new PagedResult<GroupSummaryResult> { Items = [.. await grid.ReadAsync<GroupSummaryResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion Helpers
    }
}
