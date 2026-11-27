namespace CatholicConnect.Event.Infrastructure.Models.Output.RoleRight
{
    /// <summary>
    /// A role whose page rights can be edited (the role picker of the Role Rights page).
    /// </summary>
    public class RoleRightRoleResult
    {
        /// <summary>
        /// Gets or sets the role identifier.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One page of the portal with the access a role has on it in the signed-in organisation (a row of the Role Rights grid).
    /// </summary>
    public class RoleRightResult
    {
        /// <summary>
        /// Gets or sets the page identifier (Event.ModuleFeature.Id).
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the page title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the title of the section the page belongs to, or an empty text when it has none.
        /// </summary>
        public string GroupTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the route path of the page.
        /// </summary>
        public string RoutePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the effective access: 0 None, 1 Read/Write, 2 Read Only.
        /// </summary>
        public int AccessRight { get; set; }
    }
}
