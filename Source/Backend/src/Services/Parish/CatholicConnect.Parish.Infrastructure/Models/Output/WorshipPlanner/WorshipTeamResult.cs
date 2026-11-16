namespace CatholicConnect.Parish.Infrastructure.Models.Output.WorshipPlanner
{
    /// <summary>
    /// The columns of a worship team the list and the form share.
    /// </summary>
    public class WorshipTeamBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One row of the teams of a scope (Parish.usp_WorshipTeam_Manage ActionId 5): the shared columns and the member counts.
    /// </summary>
    public class WorshipTeamListResult: WorshipTeamBaseResult
    {
        /// <summary>Gets or sets the number of active members.</summary>
        public int ActiveCount { get; set; }

        /// <summary>Gets or sets the number of inactive members.</summary>
        public int InactiveCount { get; set; }
    }

    /// <summary>
    /// One member of a team for the form (Parish.usp_WorshipTeam_Manage ActionId 4, second result set).
    /// </summary>
    public class WorshipTeamMemberResult
    {
        /// <summary>Gets or sets the user.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the user's first and last name.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>Gets or sets the worship role.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the worship role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is active in the team.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One team for the form (Parish.usp_WorshipTeam_Manage ActionId 4): the shared columns, the service and the members.
    /// </summary>
    public class WorshipTeamResult: WorshipTeamBaseResult
    {
        /// <summary>Gets or sets the worship service of a service team, or null for a parish-level team.</summary>
        public int? ServiceId { get; set; }

        /// <summary>Gets or sets the members by name.</summary>
        public List<WorshipTeamMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// The lists of the team form (Parish.usp_WorshipTeam_Manage ActionId 6): the worship roles of the parish and the sign-in roles held by its active users
    /// (the filter of the user select).
    /// </summary>
    public class WorshipTeamOptionsResult
    {
        /// <summary>Gets or sets the live worship roles of the parish (Id, Name).</summary>
        public List<LookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the sign-in roles (dbo.Role) held by active users of the parish (Id, Name).</summary>
        public List<LookupResult> LoginRoles { get; set; } = [];
    }

    /// <summary>
    /// One worship role of the parish with its usage (Parish.usp_WorshipRole_Manage ActionId 5).
    /// </summary>
    public class WorshipRoleResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a member of a live team uses the role (it cannot be deleted then).</summary>
        public bool InUse { get; set; }
    }
}
