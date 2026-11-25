namespace CatholicConnect.Event.Infrastructure.Models.Output.Role
{
    /// <summary>
    /// A role of the organisation as a pick list shows it (the Role field of the user form).
    /// </summary>
    public class RoleOptionResult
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
    /// A role of the organisation as the Roles list and the edit form show it.
    /// </summary>
    public class OrganizationRoleResult: RoleOptionResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether this is the built-in Event Manager role, which cannot be renamed or deleted.
        /// </summary>
        public bool IsBuiltIn { get; set; }

        /// <summary>
        /// Gets or sets the number of staff users of the organisation who hold the role.
        /// </summary>
        public int UserCount { get; set; }

        /// <summary>
        /// Gets or sets the date the role was created (the list only).
        /// </summary>
        public DateTime CreatedDate { get; set; }
    }

    /// <summary>
    /// The result codes of Event.usp_Role_Manage (script 161) in the Result column of a write: a new identifier above 0 after an add, otherwise one of these.
    /// </summary>
    public enum RoleSaveStatus
    {
        /// <summary>A live role of the organisation already has this name.</summary>
        NameExists = -1,

        /// <summary>The role is the built-in Event Manager role (read only).</summary>
        BuiltIn = -2,

        /// <summary>Staff still hold the role, so it cannot be deleted.</summary>
        InUse = -3,

        /// <summary>The name is empty.</summary>
        ValueRejected = -6,

        /// <summary>The role is not a role of the organisation (or the organisation does not exist).</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
