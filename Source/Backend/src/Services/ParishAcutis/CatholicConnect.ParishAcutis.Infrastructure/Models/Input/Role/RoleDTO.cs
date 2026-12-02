namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Role
{
    /// <summary>
    /// The key of one Acutis role: the identifier only (read one and delete). Bound from the query string of RoleController.GetRoleById and DeleteRole.
    /// </summary>
    public class RoleKeyDTO
    {
        /// <summary>
        /// Gets or sets the role identifier (ParishAcutis.Role.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The editable column of an Acutis role: its name.
    /// </summary>
    public class RoleBaseDTO
    {
        /// <summary>
        /// Gets or sets the role name (unique among the roles that are not deleted).
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to add an Acutis role. Bound from the JSON body of RoleController.SaveRole. The creator is the signed-in user, never a value of the request.
    /// </summary>
    public class RoleDTO: RoleBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update (rename) an Acutis role: the editable column plus the identifier. Bound from the JSON body of RoleController.UpdateRole.
    /// </summary>
    public class RoleUpdateDTO: RoleBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the role to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the role list: paging, search (anywhere in the name, the type text or the users figure) and sort (name, type, users). Bound from the query string of RoleController.GetRoleList.
    /// </summary>
    public class RoleQueryDTO: PagedQueryDTO
    {
    }
}
