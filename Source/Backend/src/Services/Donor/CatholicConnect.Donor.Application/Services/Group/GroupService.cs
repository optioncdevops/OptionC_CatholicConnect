namespace CatholicConnect.Donor.Application.Services.Group
{
    /// <summary>
    /// Business-logic implementation of IGroupService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IGroupRepository (which passes the caller of the token), maps the outcome codes of the procedure (GroupOutcome) to a status and a
    ///   catalog message, and owns every ResultArgs.
    /// </summary>
    public class GroupService(IGroupRepository repository, UserContextData userContext, ILogger<GroupService> logger): IGroupService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the groups the caller created.
        /// </summary>
        /// <remarks>
        /// Purpose: The Created Groups tab (legacy GetCreatedGroupList ActionId 1, which took the donor from the browser).
        /// Request Flow: GroupController.GetCreated() -> GroupService.GetCreatedAsync() -> IGroupRepository.GetCreatedAsync().
        /// Validation Details: GroupQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IGroupRepository.GetCreatedAsync() (Donor.usp_Group_Manage ActionId 5).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetCreatedAsync(GroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetCreatedAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the caller's invitations and of the groups he joined but did not create.
        /// </summary>
        /// <remarks>
        /// Purpose: The Referred Groups tab (legacy GetCreatedGroupList ActionId 5).
        /// Request Flow: GroupController.GetReferred() -> GroupService.GetReferredAsync() -> IGroupRepository.GetReferredAsync().
        /// Validation Details: GroupQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IGroupRepository.GetReferredAsync() (Donor.usp_Group_Manage ActionId 6).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetReferredAsync(GroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetReferredAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a group with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The members modal and the edit form (legacy GetGroupDetails / GetGroupMembersList, which had no member check).
        /// Request Flow: GroupController.GetById() -> GroupService.GetByIdAsync() -> IGroupRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A caller who is not invited to or joined the group (another donor's group included) is NotFound.
        /// Repository Interaction: Calls IGroupRepository.GetByIdAsync() (Donor.usp_Group_Manage ActionId 4).
        /// Response Details: Success with "Data Retrieved Successfully." and a GroupResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the group.</returns>
        public async Task<ResultArgs> GetByIdAsync(int groupId)
        {
            var result = new ResultArgs();
            try
            {
                var group = await repository.GetByIdAsync(groupId);
                if (group is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = group;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the pending invitations of e-mails without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Invitations of the edit form (legacy new-groupmembers, which had no check).
        /// Request Flow: GroupController.GetPendingInvitations() -> GroupService.GetPendingInvitationsAsync() -> IGroupRepository.GetPendingInvitationsAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success with the rows; NotFound NotFound; NotGroupAdmin Forbidden; any other code InternalServerError.
        /// Repository Interaction: Calls IGroupRepository.GetPendingInvitationsAsync() (Donor.usp_Group_Manage ActionId 12).
        /// Response Details: Success with the invitations; NotFound; Forbidden "Only A Group Admin Can Change This Group."; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the invitations.</returns>
        public async Task<ResultArgs> GetPendingInvitationsAsync(int groupId)
        {
            var result = new ResultArgs();
            try
            {
                var list = await repository.GetPendingInvitationsAsync(groupId);
                ApplyOutcome(result, list.Outcome, ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                if (result.StatusCode == ErrorCodes.Success)
                {
                    result.ResultData = list.Items;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetGroupsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a group with the caller as its creator and admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Group (legacy save-group / Donor.SaveGroupDetails, which took the creator and the organisation from the browser).
        /// Request Flow: GroupController.Create() -> GroupService.CreateAsync() -> IGroupRepository.CreateAsync().
        /// Validation Details: GroupCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure (the group and the creator's member row).
        /// Repository Interaction: Calls IGroupRepository.CreateAsync() (Donor.usp_Group_Manage ActionId 1).
        /// Response Details: Created "Saved Successfully." with { outcome, groupId }; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The type, name and purpose.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(GroupCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                ApplyOutcome(result, saved.Outcome, ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                if (result.StatusCode == ErrorCodes.Created)
                {
                    result.ResultData = saved;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveGroupFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Invites e-mails to a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Invite of the edit form (legacy CheckEmail and save-groupmember, which wrote invitations before Save and parsed CSV lists).
        /// Request Flow: GroupController.Invite() -> GroupService.InviteAsync() -> IGroupRepository.InviteAsync().
        /// Validation Details: GroupInviteDTOValidator ran before the action (1 to 50 distinct valid e-mails).
        /// Business Logic: Outcomes: Done Success "Saved Successfully." with { invited, pending, alreadyMembers }, or Conflict "Group Member Exists
        /// Already." (with the same data) when every e-mail was already invited or joined; NotFound NotFound; NotGroupAdmin Forbidden. No mail is
        /// sent (mail is off; the invitation link is phase 4).
        /// Repository Interaction: Calls IGroupRepository.InviteAsync() (Donor.usp_Group_Manage ActionId 7).
        /// Response Details: Success; Conflict; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group and the e-mails.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> InviteAsync(GroupInviteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var invite = await repository.InviteAsync(input);
                ApplyOutcome(result, invite.Outcome, ErrorCodes.Success, ErrorMessages.SavedSuccessfully);
                if (result.StatusCode == ErrorCodes.Success)
                {
                    result.ResultData = invite;
                    if (invite.Invited + invite.Pending == 0)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.GroupMemberExists;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveGroupFailed, input.GroupId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name and purpose of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the edit form (legacy save-group, which changed any group without an owner check).
        /// Request Flow: GroupController.Update() -> GroupService.UpdateAsync() -> IGroupRepository.UpdateAsync().
        /// Validation Details: GroupUpdateDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotGroupAdmin Forbidden; any other code InternalServerError.
        /// Repository Interaction: Calls IGroupRepository.UpdateAsync() (Donor.usp_Group_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group, name and purpose.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(GroupUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await WriteAsync(input.GroupId, () => repository.UpdateAsync(input), ErrorMessages.UpdatedSuccessfully);
        }

        /// <summary>
        /// Saves the admin flag and relation type of members of a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The members table of the edit form (legacy save-groupmember ActionId 2).
        /// Request Flow: GroupController.UpdateMembers() -> GroupService.UpdateMembersAsync() -> IGroupRepository.UpdateMembersAsync().
        /// Validation Details: GroupMembersDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotGroupAdmin Forbidden; RelationTypeInvalid UnprocessableEntity.
        /// Repository Interaction: Calls IGroupRepository.UpdateMembersAsync() (Donor.usp_Group_Manage ActionId 8).
        /// Response Details: Success "Updated Successfully."; NotFound; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group and the rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMembersAsync(GroupMembersDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateMembersAsync(input);
                ApplyOutcome(result, saved.Outcome, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveGroupFailed, input.GroupId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Answers the caller's own invitation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Referred Groups (legacy update-group-operations ActionId 1, a GET that changed any member row).
        /// Request Flow: GroupController.Respond() -> GroupService.RespondAsync() -> IGroupRepository.RespondAsync().
        /// Validation Details: GroupRespondDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success "Joined Successfully." or "Rejected Successfully."; NotFound (no open invitation of the caller)
        /// NotFound; any other code InternalServerError.
        /// Repository Interaction: Calls IGroupRepository.RespondAsync() (Donor.usp_Group_Manage ActionId 9).
        /// Response Details: Success; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group and the answer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RespondAsync(GroupRespondDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await WriteAsync(input.GroupId, () => repository.RespondAsync(input), input.Accept ? DonorMessages.InvitationJoined : DonorMessages.InvitationRejected);
        }

        /// <summary>
        /// Leaves a group the caller joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Exit (legacy exit-group-member, which passed the member id as a bit and changed member 1).
        /// Request Flow: GroupController.Exit() -> GroupService.ExitAsync() -> IGroupRepository.ExitAsync().
        /// Validation Details: GroupIdDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success "Exited Successfully."; NotFound NotFound; NotJoined UnprocessableEntity.
        /// Repository Interaction: Calls IGroupRepository.ExitAsync() (Donor.usp_Group_Manage ActionId 10).
        /// Response Details: Success; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ExitAsync(GroupIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await WriteAsync(input.GroupId, () => repository.ExitAsync(input.GroupId), DonorMessages.ExitedSuccessfully);
        }

        /// <summary>
        /// Marks the caller's own invitation as read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening an invitation of Referred Groups (legacy UpdateReadInvitation, inline SQL on any member row).
        /// Request Flow: GroupController.MarkRead() -> GroupService.MarkReadAsync() -> IGroupRepository.MarkReadAsync().
        /// Validation Details: GroupIdDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound.
        /// Repository Interaction: Calls IGroupRepository.MarkReadAsync() (Donor.usp_Group_Manage ActionId 14).
        /// Response Details: Success "Updated Successfully."; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkReadAsync(GroupIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return await WriteAsync(input.GroupId, () => repository.MarkReadAsync(input.GroupId), ErrorMessages.UpdatedSuccessfully);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a group.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Created Groups (legacy delete-group, a GET without an owner check).
        /// Request Flow: GroupController.Delete() -> GroupService.DeleteAsync() -> IGroupRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotGroupAdmin (neither the creator nor a group admin) Forbidden.
        /// Repository Interaction: Calls IGroupRepository.DeleteAsync() (Donor.usp_Group_Manage ActionId 3).
        /// Response Details: Success "Deleted Successfully."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int groupId)
        {
            return await WriteAsync(groupId, () => repository.DeleteAsync(groupId), ErrorMessages.DeleteSuccess);
        }

        /// <summary>
        /// Removes a member from a group the caller administers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a member row of the edit form (legacy delete-group-member, a GET without a check).
        /// Request Flow: GroupController.RemoveMember() -> GroupService.RemoveMemberAsync() -> IGroupRepository.RemoveMemberAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotGroupAdmin Forbidden; CreatorNotRemovable and CannotRemoveSelf
        /// UnprocessableEntity.
        /// Repository Interaction: Calls IGroupRepository.RemoveMemberAsync() (Donor.usp_Group_Manage ActionId 11).
        /// Response Details: Success "Deleted Successfully."; NotFound; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveMemberAsync(int groupId, int memberId)
        {
            return await WriteAsync(groupId, () => repository.RemoveMemberAsync(groupId, memberId), ErrorMessages.DeleteSuccess);
        }

        /// <summary>
        /// Deletes a pending invitation of an e-mail without an account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of a pending invitation (legacy delete-newgroupmember, which left the placeholder member behind).
        /// Request Flow: GroupController.DeletePendingInvitation() -> GroupService.DeletePendingInvitationAsync() -> IGroupRepository.DeletePendingInvitationAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound; NotGroupAdmin Forbidden.
        /// Repository Interaction: Calls IGroupRepository.DeletePendingInvitationAsync() (Donor.usp_Group_Manage ActionId 13).
        /// Response Details: Success "Deleted Successfully."; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePendingInvitationAsync(int groupId, int invitationId)
        {
            return await WriteAsync(groupId, () => repository.DeletePendingInvitationAsync(groupId, invitationId), ErrorMessages.DeleteSuccess);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps the outcome code of the group procedure to the status and message of the answer.
        /// </summary>
        /// <param name="result">The answer to fill.</param>
        /// <param name="outcome">The outcome code of the procedure.</param>
        /// <param name="successCode">The status of a done write.</param>
        /// <param name="successMessage">The message of a done write.</param>
        internal static void ApplyOutcome(ResultArgs result, int outcome, int successCode, string successMessage)
        {
            switch ((GroupOutcome)outcome)
            {
                case GroupOutcome.Done:
                    result.StatusCode = successCode;
                    result.StatusMessage = successMessage;
                    break;
                case GroupOutcome.NotFound:
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    break;
                case GroupOutcome.NotGroupAdmin:
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = DonorMessages.NotGroupAdmin;
                    break;
                case GroupOutcome.NotJoined:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.NotJoinedMember;
                    break;
                case GroupOutcome.CreatorNotRemovable:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.CreatorNotRemovable;
                    break;
                case GroupOutcome.CannotRemoveSelf:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.CannotRemoveSelf;
                    break;
                case GroupOutcome.RelationTypeInvalid:
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.RelationTypeInvalid;
                    break;
                default:
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                    break;
            }
        }

        /// <summary>
        /// Runs a write that answers a GroupSaveResult and maps its outcome; an exception is logged and answered InternalServerError.
        /// </summary>
        /// <param name="groupId">The group (for the log).</param>
        /// <param name="write">The repository call.</param>
        /// <param name="successMessage">The message of a done write.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        private async Task<ResultArgs> WriteAsync(int groupId, Func<Task<GroupSaveResult>> write, string successMessage)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await write();
                ApplyOutcome(result, saved.Outcome, ErrorCodes.Success, successMessage);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveGroupFailed, groupId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion Helpers
    }
}
