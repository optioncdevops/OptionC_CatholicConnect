namespace CatholicConnect.Event.Infrastructure.Models.Input.Role
{
    /// <summary>
    /// Input DTO of the Roles page (the add and the rename form): the name of a role of the signed-in user's organisation. The organisation is never part of an input.
    /// </summary>
    public class RoleDTO
    {
        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The query of the role list: the paging, search and sort values (the organisation is the token's).
    /// </summary>
    public class RoleQueryDTO: PagedQueryDTO
    {
    }
}
