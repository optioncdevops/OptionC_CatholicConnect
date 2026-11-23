namespace CatholicConnect.Congregation.Infrastructure.Models.Input.User
{
    /// <summary>
    /// The query of User/GetUsers: paging, search (first name, last name or e-mail prefix), sort (name, email, role, province, house, diocese, status, lastSignInAt), and the
    /// optional role and status filters. The congregation and the province come from the token.
    /// </summary>
    public class UserQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the role filter (1 Provincial, 2 Local Superior), or null for both.</summary>
        public byte? Role { get; set; }

        /// <summary>Gets or sets the status filter, or null for active and inactive accounts.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The body of User/DeactivateUser and User/ResetUserPassword: the account.
    /// </summary>
    public class UserIdDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of User/SaveUser (the invite of a Local Superior): the names, the e-mail the invite is sent to and the house. No password: the invite link sets it.
    /// </summary>
    public class UserBaseDTO
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address, the login of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the house the Local Superior leads (a house of a presence in the Provincial's scope).</summary>
        public int HouseId { get; set; }
    }

    /// <summary>
    /// The body of User/UpdateUser: the account and its new names, e-mail and house.
    /// </summary>
    public class UserDTO: UserBaseDTO
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }
    }
}
