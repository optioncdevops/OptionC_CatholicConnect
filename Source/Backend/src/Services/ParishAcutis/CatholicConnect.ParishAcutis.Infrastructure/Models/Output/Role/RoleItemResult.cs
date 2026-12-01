namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Role
{
    /// <summary>
    /// The columns every role output shows: the identifier and the name.
    /// </summary>
    public class RoleBaseResult
    {
        /// <summary>
        /// Gets or sets the role identifier (ParishAcutis.Role.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One role of the list and of the edit form: the name, whether it is a system role (read only: it cannot be renamed or deleted) and how many accounts that are
    /// not deleted have it (a role with accounts cannot be deleted). Mapped by Dapper from ParishAcutis.usp_Role_Manage (ActionId 4 and 5).
    /// </summary>
    public class RoleItemResult: RoleBaseResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the role is a system role.
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets the number of accounts that are not deleted and have the role.
        /// </summary>
        public int UserCount { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_Role_Manage.
    /// </summary>
    public class RoleSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a negative or zero RoleSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_Role_Manage (an add returns the new id when positive).
    /// </summary>
    public enum RoleSaveStatus
    {
        /// <summary>A role with the same name exists.</summary>
        NameExists = -1,

        /// <summary>The role is a system role: it cannot be renamed or deleted.</summary>
        SystemRole = -2,

        /// <summary>An account that is not deleted has the role, so a delete is refused.</summary>
        InUse = -3,

        /// <summary>The role does not exist or is deleted.</summary>
        NotFound = 0,

        /// <summary>The role was updated or deleted.</summary>
        Done = 1
    }
}
