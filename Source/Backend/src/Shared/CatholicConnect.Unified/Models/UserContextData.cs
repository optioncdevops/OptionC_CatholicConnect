namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// The signed-in user as the Auth service loads it before it issues a token; the values become the JWT claims
    /// named in <c>Constant.SessionField</c>.
    /// </summary>
    public class UserContextData
    {
        /// <summary>
        /// Gets or sets the user rows; the first row is the signed-in user.
        /// </summary>
        public IEnumerable<UserDetails> UserDetails { get; set; } = [];

        /// <summary>
        /// Gets or sets the identifier of the user.
        /// </summary>
        public int UserId { get; set; }
    }

    /// <summary>
    /// Identity, name and role of one user.
    /// </summary>
    public class UserDetails
    {
        /// <summary>
        /// Gets or sets the identifier of the user.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the login name.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the user's role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the user's role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }
    }
}
