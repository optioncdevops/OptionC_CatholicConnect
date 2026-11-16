namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the slice B donor services (groups, organisation view, subscriptions): every method answers with the same
    /// configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeGroupServices: IGroupService, IMembershipService, ISubscriptionService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCreatedAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCreatedAsync(GroupQueryDTO query)
        {
            return Record(nameof(GetCreatedAsync), query);
        }

        /// <summary>Records GetReferredAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReferredAsync(GroupQueryDTO query)
        {
            return Record(nameof(GetReferredAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int groupId)
        {
            return Record(nameof(GetByIdAsync), groupId);
        }

        /// <summary>Records GetPendingInvitationsAsync.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPendingInvitationsAsync(int groupId)
        {
            return Record(nameof(GetPendingInvitationsAsync), groupId);
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(GroupCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records InviteAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> InviteAsync(GroupInviteDTO input)
        {
            return Record(nameof(InviteAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(GroupUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records UpdateMembersAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMembersAsync(GroupMembersDTO input)
        {
            return Record(nameof(UpdateMembersAsync), input);
        }

        /// <summary>Records RespondAsync of a group invitation.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RespondAsync(GroupRespondDTO input)
        {
            return Record(nameof(RespondAsync), input);
        }

        /// <summary>Records ExitAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExitAsync(GroupIdDTO input)
        {
            return Record(nameof(ExitAsync), input);
        }

        /// <summary>Records MarkReadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkReadAsync(GroupIdDTO input)
        {
            return Record(nameof(MarkReadAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int groupId)
        {
            return Record(nameof(DeleteAsync), groupId);
        }

        /// <summary>Records RemoveMemberAsync.</summary>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The argument recorded.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveMemberAsync(int groupId, int memberId)
        {
            return Record(nameof(RemoveMemberAsync), memberId);
        }

        /// <summary>Records DeletePendingInvitationAsync.</summary>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The argument recorded.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePendingInvitationAsync(int groupId, int invitationId)
        {
            return Record(nameof(DeletePendingInvitationAsync), invitationId);
        }

        /// <summary>Records GetListAsync of the organisation view.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(MembershipQueryDTO query)
        {
            return Record(nameof(IMembershipService.GetListAsync), query);
        }

        /// <summary>Records RespondAsync of an organisation invitation.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RespondAsync(MembershipRespondDTO input)
        {
            return Record(nameof(IMembershipService.RespondAsync), input);
        }

        /// <summary>Records GetListAsync of the subscriptions.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync()
        {
            return Record(nameof(ISubscriptionService.GetListAsync));
        }

        /// <summary>Records GetOrganizationHistoryAsync.</summary>
        /// <param name="organizationId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationHistoryAsync(int organizationId)
        {
            return Record(nameof(GetOrganizationHistoryAsync), organizationId);
        }

        /// <summary>Records GetGroupHistoryAsync.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupHistoryAsync(int groupId)
        {
            return Record(nameof(GetGroupHistoryAsync), groupId);
        }

        /// <summary>Records GetLogoAsync.</summary>
        /// <param name="organizationId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLogoAsync(int organizationId)
        {
            return Record(nameof(GetLogoAsync), organizationId);
        }

        /// <summary>Records SetOrganizationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetOrganizationAsync(OrganizationSubscriptionDTO input)
        {
            return Record(nameof(SetOrganizationAsync), input);
        }

        /// <summary>Records SetGroupAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetGroupAsync(GroupSubscriptionDTO input)
        {
            return Record(nameof(SetGroupAsync), input);
        }
    }
}
