namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.UserRight
{
    /// <summary>
    /// The identifier and the name of a selectable role of the User Rights screen (ParishAcutis.usp_UserRight_Manage ActionId 1).
    /// </summary>
    public class UserRightOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier (ParishAcutis.Role.Id or dbo.Role.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the role.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The first result set of the get-rights action (ParishAcutis.usp_UserRight_Manage ActionId 2): the outcome and the name of the role.
    /// </summary>
    public class UserRightHeaderResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 ok, or a negative UserRightStatus (-1 the role is not a role of the portal).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the name of the role, or null when the outcome is not 1.
        /// </summary>
        public string? RoleName { get; set; }
    }

    /// <summary>
    /// One feature of the portal menu with the effective access of the role (ParishAcutis.usp_UserRight_Manage ActionId 2, second result set).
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
        /// Gets or sets the effective access of the role: 0 Deny (also when no right is stored), 1 Read/Write, 2 Read Only; null on the common place of the Diocese and Parish portals when the dioceses or parishes hold different values for the feature.
        /// </summary>
        public int? AccessRight { get; set; }
    }

    /// <summary>
    /// What the repository reads for the get-rights action: the header row and the feature tree (empty when the outcome is not 1).
    /// </summary>
    public class UserRightsReadResult: UserRightHeaderResult
    {
        /// <summary>
        /// Gets or sets the features of the portal with the effective access of the role, in menu order.
        /// </summary>
        public List<UserRightFeatureResult> Features { get; set; } = [];
    }

    /// <summary>
    /// The answer of the get-rights action: the role the rights belong to and the feature tree with the effective access of the role.
    /// </summary>
    public class UserRightsResult
    {
        /// <summary>
        /// Gets or sets the portal: 1 Acutis, 2 Diocese, 3 Parish.
        /// </summary>
        public int PortalId { get; set; }

        /// <summary>
        /// Gets or sets the role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the features of the portal with the effective access of the role, in menu order.
        /// </summary>
        public List<UserRightFeatureResult> Features { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the save action of ParishAcutis.usp_UserRight_Manage (ActionId 3).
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
    /// The outcome codes of the get-rights and save actions of ParishAcutis.usp_UserRight_Manage.
    /// </summary>
    public enum UserRightStatus
    {
        /// <summary>The role is not a role of the portal (for the Diocese and Parish portals: not a system role).</summary>
        InvalidRole = -1,

        /// <summary>A feature does not exist in the portal, is not active or is a header or group (no route), so it cannot take a right.</summary>
        InvalidFeature = -3,

        /// <summary>An access right is not 0, 1 or 2.</summary>
        InvalidAccess = -4,

        /// <summary>The save would take away the signed-in user's own User Rights access.</summary>
        OwnAccess = -5,

        /// <summary>The save would lower the Acutis Admin role below Read/Write on User Rights.</summary>
        AdminFloor = -6,

        /// <summary>The save would lower the Admin role below Read/Write on the User Rights page of a parish.</summary>
        ParishAdminFloor = -8,

        /// <summary>The rights were saved (or read).</summary>
        Done = 1
    }
}
