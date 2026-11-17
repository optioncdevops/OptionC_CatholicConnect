namespace CatholicConnect.Donor.Infrastructure.Models.Input.Group
{
    /// <summary>
    /// Input DTO of Add Group (Donor): the type, the name and the purpose. The creator is the signed-in user and the organisation the one of the
    /// token, never an input.
    /// </summary>
    public class GroupCreateDTO
    {
        /// <summary>
        /// Gets or sets the group name (required, at most 100 characters).
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the purpose of the group (required, at most 1000 characters).
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the group is a family group (otherwise a friends group); kept as created (legacy).
        /// </summary>
        public bool IsFamilyGroup { get; set; }
    }

    /// <summary>
    /// Input DTO of Edit Group: a group the caller administers, its name and purpose (the type does not change, legacy).
    /// </summary>
    public class GroupUpdateDTO
    {
        /// <summary>
        /// Gets or sets the group to change.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the group name (required, at most 100 characters).
        /// </summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the purpose of the group (required, at most 1000 characters).
        /// </summary>
        public string Purpose { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query DTO of the Created Groups and Referred Groups lists: paging, search (group name prefix) and sortBy name (default) or created.
    /// </summary>
    public class GroupQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of a group action that names only the group (Exit, MarkRead).
    /// </summary>
    public class GroupIdDTO
    {
        /// <summary>
        /// Gets or sets the group.
        /// </summary>
        public int GroupId { get; set; }
    }

    /// <summary>
    /// Input DTO of the invitation of e-mails to a group the caller administers (1 to 50 addresses).
    /// </summary>
    public class GroupInviteDTO
    {
        /// <summary>
        /// Gets or sets the group.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail addresses to invite (each at most 50 characters).
        /// </summary>
        public List<string> Emails { get; set; } = [];
    }

    /// <summary>
    /// One member row of a members save: the admin flag and, for a family group, the relation type.
    /// </summary>
    public class GroupMemberUpdateItemDTO
    {
        /// <summary>
        /// Gets or sets the member row (Donor.DonorGroupMembers.GMemberId).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the member administers the group (the creator always does).
        /// </summary>
        public bool IsGroupAdmin { get; set; }

        /// <summary>
        /// Gets or sets the relation type of a family group member: 101 Mother, 102 Father, or null.
        /// </summary>
        public int? RelationType { get; set; }
    }

    /// <summary>
    /// Input DTO of the members save of a group the caller administers (1 to 100 rows).
    /// </summary>
    public class GroupMembersDTO
    {
        /// <summary>
        /// Gets or sets the group.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets the member rows to save.
        /// </summary>
        public List<GroupMemberUpdateItemDTO> Members { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of the answer to the caller's own group invitation.
    /// </summary>
    public class GroupRespondDTO
    {
        /// <summary>
        /// Gets or sets the group of the invitation.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the invitation is accepted (Join) or rejected.
        /// </summary>
        public bool Accept { get; set; }
    }
}
