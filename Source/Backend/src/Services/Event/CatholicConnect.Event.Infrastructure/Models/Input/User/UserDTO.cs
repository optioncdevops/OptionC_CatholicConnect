namespace CatholicConnect.Event.Infrastructure.Models.Input.User
{
    /// <summary>
    /// The editable columns of an Event staff user (the add and the update form): the name, the phone and the role (a role of the organisation, script 161). The organisation and
    /// the access flags are never part of an input.
    /// </summary>
    public class UserBaseDTO
    {
        /// <summary>
        /// Gets or sets the role of the user: the identifier of a role of the organisation (Event.Role).
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name, or null.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the phone number as typed, or null.
        /// </summary>
        public string? Phone { get; set; }
    }

    /// <summary>
    /// Input DTO of a new Event staff user (the add form): the editable columns, the e-mail (the sign-in name, never changed afterwards) and the first password.
    /// </summary>
    public class UserDTO: UserBaseDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first password; it is encrypted in SQL Server and never returned or logged.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the Set Password dialog: the new password; it is encrypted in SQL Server and never returned or logged.
    /// </summary>
    public class UserPasswordDTO
    {
        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The query of the user list: the paging, search and sort values (the organisation is the token's).
    /// </summary>
    public class UserQueryDTO: PagedQueryDTO
    {
    }
}
