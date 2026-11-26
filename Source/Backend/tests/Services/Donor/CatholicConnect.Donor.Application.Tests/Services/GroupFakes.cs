namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IGroupRepository: answers the configured rows and outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeGroupRepository: IGroupRepository
    {
        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public GroupResult? Group { get; set; }

        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)GroupOutcome.Done;

        /// <summary>Gets or sets the number of accounts an invitation invited.</summary>
        public int Invited { get; set; } = 1;

        /// <summary>Gets or sets the number of pending invitations an invitation created.</summary>
        public int Pending { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input or argument received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Records the input and returns the outcome, or throws.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        private Task<GroupSaveResult> Save(object input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new GroupSaveResult { Outcome = Outcome, GroupId = 9 });
        }

        /// <summary>Returns a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<GroupSummaryResult>> GetCreatedAsync(GroupQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<GroupSummaryResult> { Items = [new GroupSummaryResult { GroupId = 9, IsCreator = true }], TotalCount = 1 });
        }

        /// <summary>Returns a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<GroupSummaryResult>> GetReferredAsync(GroupQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<GroupSummaryResult> { Items = [new GroupSummaryResult { GroupId = 8, MyStatusId = 1 }], TotalCount = 1 });
        }

        /// <summary>Returns the configured group.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The group, or null.</returns>
        public Task<GroupResult?> GetByIdAsync(int groupId)
        {
            LastInput = groupId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Group);
        }

        /// <summary>Returns the outcome and one invitation.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome and the invitations.</returns>
        public Task<GroupInvitationListResult> GetPendingInvitationsAsync(int groupId)
        {
            LastInput = groupId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new GroupInvitationListResult { Outcome = Outcome, Items = [new GroupInvitationResult { InvitationId = 3, Email = "new@example.org" }] });
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> CreateAsync(GroupCreateDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the input and returns the outcome with the configured counts.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupInviteResult> InviteAsync(GroupInviteDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new GroupInviteResult { Outcome = Outcome, Invited = Invited, Pending = Pending, AlreadyMembers = ["old@example.org"] });
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> UpdateAsync(GroupUpdateDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupMembersSaveResult> UpdateMembersAsync(GroupMembersDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new GroupMembersSaveResult { Outcome = Outcome, RowsAffected = 1 });
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> RespondAsync(GroupRespondDTO input)
        {
            return Save(input);
        }

        /// <summary>Records the group and returns the outcome.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> ExitAsync(int groupId)
        {
            return Save(groupId);
        }

        /// <summary>Records the group and returns the outcome.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> MarkReadAsync(int groupId)
        {
            return Save(groupId);
        }

        /// <summary>Records the group and returns the outcome.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> DeleteAsync(int groupId)
        {
            return Save(groupId);
        }

        /// <summary>Records the member and returns the outcome.</summary>
        /// <param name="groupId">The group.</param>
        /// <param name="memberId">The member row.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> RemoveMemberAsync(int groupId, int memberId)
        {
            return Save(memberId);
        }

        /// <summary>Records the invitation and returns the outcome.</summary>
        /// <param name="groupId">The group.</param>
        /// <param name="invitationId">The invitation.</param>
        /// <returns>The outcome.</returns>
        public Task<GroupSaveResult> DeletePendingInvitationAsync(int groupId, int invitationId)
        {
            return Save(invitationId);
        }
    }

    /// <summary>
    /// Hand-written fake of IMembershipRepository: answers a page of one row and the configured outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeMembershipRepository: IMembershipRepository
    {
        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)GroupOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<MembershipResult>> GetListAsync(MembershipQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MembershipResult> { Items = [new MembershipResult { MembershipId = 4, OrganizationId = 1040 }], TotalCount = 1 });
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<MembershipSaveResult> RespondAsync(MembershipRespondDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new MembershipSaveResult { Outcome = Outcome, MembershipId = 4 });
        }
    }

    /// <summary>
    /// Hand-written fake of ISubscriptionRepository: answers the configured rows and outcome, records the inputs, or throws.
    /// </summary>
    public sealed class FakeSubscriptionRepository: ISubscriptionRepository
    {
        /// <summary>Gets or sets the answer of both history reads.</summary>
        public SubscriptionHistoryResult? History { get; set; }

        /// <summary>Gets or sets the answer of GetLogoFileNameAsync.</summary>
        public SubscriptionLogoResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome code of every write.</summary>
        public int Outcome { get; set; } = (int)GroupOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation of the list has DMS access.</summary>
        public bool HasDmsAccess { get; set; } = true;

        /// <summary>Gets the last input or argument received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns one organisation (paid 25.00, provider ids 55 and 66) and one group.</summary>
        /// <returns>The lists.</returns>
        public Task<SubscriptionListResult> GetListAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new SubscriptionListResult { Organizations = [new SubscriptionOrganizationResult { OrganizationId = 1040, IsSubscribed = true, PaidAmount = 25m, HasDmsAccess = HasDmsAccess, ProviderOrganizationId = 55, ProviderUserId = 66 }], Groups = [new SubscriptionGroupResult { GroupId = 9 }] });
        }

        /// <summary>Returns the configured history.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The history, or null.</returns>
        public Task<SubscriptionHistoryResult?> GetOrganizationHistoryAsync(int organizationId)
        {
            LastInput = organizationId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Returns the configured history.</summary>
        /// <param name="groupId">The group.</param>
        /// <returns>The history, or null.</returns>
        public Task<SubscriptionHistoryResult?> GetGroupHistoryAsync(int groupId)
        {
            LastInput = groupId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Returns the configured file name row.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The row, or null.</returns>
        public Task<SubscriptionLogoResult?> GetLogoFileNameAsync(int organizationId)
        {
            LastInput = organizationId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StoredFile);
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<SubscriptionSaveResult> SetOrganizationAsync(OrganizationSubscriptionDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new SubscriptionSaveResult { Outcome = Outcome, OrganizationId = input?.OrganizationId ?? 0 });
        }

        /// <summary>Records the input and returns the outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<SubscriptionSaveResult> SetGroupAsync(GroupSubscriptionDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new SubscriptionSaveResult { Outcome = Outcome, GroupId = input?.GroupId ?? 0 });
        }
    }
}
