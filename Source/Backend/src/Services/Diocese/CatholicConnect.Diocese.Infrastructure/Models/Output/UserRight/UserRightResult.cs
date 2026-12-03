namespace CatholicConnect.Diocese.Infrastructure.Models.Output.UserRight
{
    /// <summary>
    /// The identifier and the name of a role the User Rights screen can edit (Diocese.usp_UserRight_Manage ActionId 1).
    /// </summary>
    public class UserRightOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier (dbo.Role.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the role.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the role is a system role: added in the Acutis system for every diocese, so its rights are read only here.
        /// </summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// The first result set of the get-rights action (Diocese.usp_UserRight_Manage ActionId 2): the outcome and the name of the role.
    /// </summary>
    public class UserRightHeaderResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 ok, or -1 when the role is not one the diocese can edit (UserRightStatus).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the name of the role, or null when the outcome is not 1.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the role is a system role (its rights are read only in this portal).
        /// </summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// One feature of the Diocese menu with the effective access of the role (Diocese.usp_UserRight_Manage ActionId 2, second result set).
    /// </summary>
    public class UserRightFeatureResult
    {
        /// <summary>
        /// Gets or sets the feature identifier.
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the parent feature, or null for a top-level entry.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the title shown in the menu.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 0 section header, 1 top item (a page, or a group when it has no route), 2 child of a group.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a right can be granted on the feature: it is a page with a route. Headers and groups cannot take a right.
        /// </summary>
        public bool CanGrant { get; set; }

        /// <summary>
        /// Gets or sets the effective access of the role in the diocese: 0 Deny (also when no right is stored), 1 Read/Write, 2 Read Only.
        /// </summary>
        public int AccessRight { get; set; }
    }

    /// <summary>
    /// What the repository reads for the get-rights action: the header row and the feature tree (empty when the outcome is not 1).
    /// </summary>
    public class UserRightsReadResult: UserRightHeaderResult
    {
        /// <summary>
        /// Gets or sets the features of the menu with the effective access of the role, in menu order.
        /// </summary>
        public List<UserRightFeatureResult> Features { get; set; } = [];
    }

    /// <summary>
    /// The answer of the get-rights action: the role the rights belong to and the feature tree with its effective access in the signed-in user's diocese.
    /// </summary>
    public class UserRightsResult
    {
        /// <summary>
        /// Gets or sets the role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the role is a system role: the screen shows its rights read only.
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets the features of the menu with the effective access of the role, in menu order.
        /// </summary>
        public List<UserRightFeatureResult> Features { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the save action of Diocese.usp_UserRight_Manage (ActionId 3).
    /// </summary>
    public class UserRightSaveResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 done, or a negative UserRightStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the number of rights inserted or updated (0 when the same rights were saved again).
        /// </summary>
        public int Changed { get; set; }
    }

    /// <summary>
    /// The outcome codes of the get-rights and save actions of Diocese.usp_UserRight_Manage.
    /// </summary>
    public enum UserRightStatus
    {
        /// <summary>The role is not one the diocese can edit (not a global role, not a role of the diocese, or deleted).</summary>
        InvalidRole = -1,

        /// <summary>A feature does not exist, is not active or is a header or group (no route), so it cannot take a right.</summary>
        InvalidFeature = -3,

        /// <summary>An access right is not 0, 1 or 2.</summary>
        InvalidAccess = -4,

        /// <summary>The save would take away the signed-in user's own User Rights access through a role the user holds.</summary>
        OwnAccess = -5,

        /// <summary>The save would lower the Admin role below Read/Write on User Rights.</summary>
        AdminFloor = -6,

        /// <summary>The role is a system role (added in the Acutis system for every diocese): only the Acutis administrator changes its rights.</summary>
        SystemRole = -7,

        /// <summary>The rights were saved (or read).</summary>
        Done = 1
    }
}
