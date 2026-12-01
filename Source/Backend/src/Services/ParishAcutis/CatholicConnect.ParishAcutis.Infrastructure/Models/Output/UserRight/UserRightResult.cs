namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.UserRight
{
    /// <summary>
    /// The identifier and the name of a selectable item of the User Rights screen: a role (ParishAcutis.usp_UserRight_Manage ActionId 1). The base of the diocese
    /// and parish entries.
    /// </summary>
    public class UserRightOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier (ParishAcutis.Role.Id or dbo.Role.Id of a role, dbo.Diocese.Id or dbo.Parish.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the role, diocese or parish.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One entry of the diocese selector (ParishAcutis.usp_UserRight_Manage ActionId 4): the name plus the diocese code.
    /// </summary>
    public class UserRightDioceseResult: UserRightOptionResult
    {
        /// <summary>
        /// Gets or sets the diocese code, or null when the diocese has none.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// One entry of the parish selector (ParishAcutis.usp_UserRight_Manage ActionId 5): the name and the code of the parish plus the name of its diocese.
    /// </summary>
    public class UserRightParishResult: UserRightDioceseResult
    {
        /// <summary>
        /// Gets or sets the name of the diocese the parish belongs to.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The first result set of the get-rights action (ParishAcutis.usp_UserRight_Manage ActionId 2): the outcome and the names of the role, the diocese and the parish.
    /// </summary>
    public class UserRightHeaderResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 ok, or a negative UserRightStatus (-1 the role does not belong to the portal, -2 the diocese is not valid, -7 the parish is not valid).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the name of the role, or null when the outcome is not 1.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the name of the diocese (Diocese portal), or null.
        /// </summary>
        public string? DioceseName { get; set; }

        /// <summary>
        /// Gets or sets the name of the parish (Parish portal), or null.
        /// </summary>
        public string? ParishName { get; set; }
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
        /// Gets or sets the effective access of the role: 0 Deny (also when no right is stored), 1 Read/Write, 2 Read Only; for all dioceses or all parishes
        /// (ApplyToAll) the access they all share, or null when they differ.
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
    /// The answer of the get-rights action: the role (and diocese or parish) the rights belong to and the feature tree with the effective access of the role.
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
        /// Gets or sets the diocese of the Diocese portal, or null for the Acutis portal.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the name of the diocese of the Diocese portal, or null.
        /// </summary>
        public string? DioceseName { get; set; }

        /// <summary>
        /// Gets or sets the parish of the Parish portal, or null for the other portals.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the name of the parish of the Parish portal, or null.
        /// </summary>
        public string? ParishName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rights are those of every diocese (Diocese portal) or every parish (Parish portal); DioceseId and ParishId are then null.
        /// </summary>
        public bool ApplyToAll { get; set; }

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
        /// <summary>The role does not belong to the portal (or the diocese).</summary>
        InvalidRole = -1,

        /// <summary>The diocese does not exist, is deleted or was not given for the Diocese portal.</summary>
        InvalidDiocese = -2,

        /// <summary>A feature does not exist in the portal, is not active or is a header or group (no route), so it cannot take a right.</summary>
        InvalidFeature = -3,

        /// <summary>An access right is not 0, 1 or 2.</summary>
        InvalidAccess = -4,

        /// <summary>The save would take away the signed-in user's own User Rights access.</summary>
        OwnAccess = -5,

        /// <summary>The save would lower the Acutis Admin role below Read/Write on User Rights.</summary>
        AdminFloor = -6,

        /// <summary>The parish does not exist, is deleted, is a mission parish or was not given for the Parish portal.</summary>
        InvalidParish = -7,

        /// <summary>The save would lower the Admin role below Read/Write on the User Rights page of a parish.</summary>
        ParishAdminFloor = -8,

        /// <summary>The rights were saved (or read).</summary>
        Done = 1
    }
}
