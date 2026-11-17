namespace CatholicConnect.Donor.Infrastructure.Models.Output.Group
{
    /// <summary>
    /// One row of the Created Groups or Referred Groups list of the signed-in donor (Donor.usp_Group_Manage ActionId 5 and 6).
    /// </summary>
    public class GroupSummaryResult
    {
        /// <summary>
        /// Gets or sets the group identifier (Donor.GroupsDetails.GroupId).
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the group name.
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the group is a family group (otherwise a friends group).
        /// </summary>
        public bool IsFamilyGroup { get; set; }

        /// <summary>
        /// Gets or sets the purpose of the group.
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the group was created.
        /// </summary>
        public DateTime? CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the number of joined members.
        /// </summary>
        public int ActiveMemberCount { get; set; }

        /// <summary>
        /// Gets or sets who invited the caller as "Last, First" (Referred Groups); empty for Created Groups.
        /// </summary>
        public string InvitedBy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the caller's status in the group: 1 Invited, 2 Joined.
        /// </summary>
        public int MyStatusId { get; set; }

        /// <summary>
        /// Gets or sets the caller's member row (Donor.DonorGroupMembers.GMemberId).
        /// </summary>
        public int MyMemberId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller administers the group (only a joined member can).
        /// </summary>
        public bool IsGroupAdmin { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller is subscribed to the group.
        /// </summary>
        public bool IsSubscribed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller has opened the invitation.
        /// </summary>
        public bool IsRead { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller created the group.
        /// </summary>
        public bool IsCreator { get; set; }
    }

    /// <summary>
    /// One group with its members, for a member of the group (Donor.usp_Group_Manage ActionId 4).
    /// </summary>
    public class GroupResult
    {
        /// <summary>
        /// Gets or sets the group identifier.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the group name.
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the purpose of the group.
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the group is a family group.
        /// </summary>
        public bool IsFamilyGroup { get; set; }

        /// <summary>
        /// Gets or sets when the group was created.
        /// </summary>
        public DateTime? CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller created the group.
        /// </summary>
        public bool IsCreator { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the caller administers the group.
        /// </summary>
        public bool IsGroupAdmin { get; set; }

        /// <summary>
        /// Gets or sets the caller's status in the group: 1 Invited, 2 Joined.
        /// </summary>
        public int MyStatusId { get; set; }

        /// <summary>
        /// Gets or sets the caller's member row.
        /// </summary>
        public int MyMemberId { get; set; }

        /// <summary>
        /// Gets or sets the members with an account (any status but deleted), the creator first.
        /// </summary>
        public List<GroupMemberDetailResult> Members { get; set; } = [];
    }

    /// <summary>
    /// One member of a group as its members see it (Donor.usp_Group_Manage ActionId 4, result set 2).
    /// </summary>
    public class GroupMemberDetailResult
    {
        /// <summary>
        /// Gets or sets the member row (Donor.DonorGroupMembers.GMemberId).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets the member's account.
        /// </summary>
        public int DonorId { get; set; }

        /// <summary>
        /// Gets or sets the name as "Last, First".
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (digits).
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the member administers the group.
        /// </summary>
        public bool IsGroupAdmin { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member created the group (always admin, never removed).
        /// </summary>
        public bool IsCreator { get; set; }

        /// <summary>
        /// Gets or sets the relation type of a family group member: 101 Mother, 102 Father, or null.
        /// </summary>
        public int? RelationType { get; set; }

        /// <summary>
        /// Gets or sets the name of the relation type, or empty.
        /// </summary>
        public string RelationTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status: 1 Invited, 2 Joined, 3 Rejected, 4 Exited.
        /// </summary>
        public int StatusId { get; set; }

        /// <summary>
        /// Gets or sets the status name: Invited, Joined, Rejected or Exited.
        /// </summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the member joined, or null.
        /// </summary>
        public DateTime? JoinedOn { get; set; }

        /// <summary>
        /// Gets or sets when the member left, or null.
        /// </summary>
        public DateTime? ExitDate { get; set; }
    }

    /// <summary>
    /// One pending invitation of an e-mail that has no account yet (Donor.usp_Group_Manage ActionId 12, result set 2).
    /// </summary>
    public class GroupInvitationResult
    {
        /// <summary>
        /// Gets or sets the invitation (Donor.Ref_NewGroupMemberDetails.Id).
        /// </summary>
        public int InvitationId { get; set; }

        /// <summary>
        /// Gets or sets the invited e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets who invited it, as "Last, First".
        /// </summary>
        public string InvitedBy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when it was invited.
        /// </summary>
        public DateTime? InvitedOn { get; set; }
    }

    /// <summary>
    /// The pending invitations of a group with the outcome of the access check (Donor.usp_Group_Manage ActionId 12).
    /// </summary>
    public class GroupInvitationListResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the invitations (empty unless the outcome is done).
        /// </summary>
        public List<GroupInvitationResult> Items { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a group write (Donor.usp_Group_Manage ActionId 1, 2, 3, 9, 10, 11, 13, 14).
    /// </summary>
    public class GroupSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the group (the new group after a create).
        /// </summary>
        public int GroupId { get; set; }
    }

    /// <summary>
    /// The outcome of an invitation (Donor.usp_Group_Manage ActionId 7): how many accounts were invited, how many unknown e-mails wait as
    /// pending invitations, and the e-mails that were already invited or joined.
    /// </summary>
    public class GroupInviteResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the number of accounts invited (new, invited again or a placeholder linked).
        /// </summary>
        public int Invited { get; set; }

        /// <summary>
        /// Gets or sets the number of e-mails without an account kept as pending invitations.
        /// </summary>
        public int Pending { get; set; }

        /// <summary>
        /// Gets or sets the e-mails already invited or joined (legacy "Group Member Exists Already").
        /// </summary>
        public List<string> AlreadyMembers { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a members save (Donor.usp_Group_Manage ActionId 8).
    /// </summary>
    public class GroupMembersSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the number of member rows changed.
        /// </summary>
        public int RowsAffected { get; set; }
    }
}
