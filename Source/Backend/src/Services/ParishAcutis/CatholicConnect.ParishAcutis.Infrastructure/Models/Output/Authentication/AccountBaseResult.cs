namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The signed-in Acutis user as the client sees it: identity and role. Never carries a password.
    /// Mapped by Dapper from result 1 of ParishAcutis.usp_Authentication_GetUser (through AccountCredentialResult) and written into the JWT claims.
    /// </summary>
    public class AccountBaseResult
    {
        /// <summary>
        /// Gets or sets the account identifier (dbo.UserAccount.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address (the login).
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
        /// Gets or sets the role of the account (dbo.Role.Id, role type 4 Acutis).
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// An account with what only the service may see: the outcome of the password check and the account state. Never sent to the client.
    /// </summary>
    public class AccountCredentialResult: AccountBaseResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the password given to the procedure is exactly the account's password (checked in SQL
        /// Server by dbo.fn_PasswordMatches); false when no password was given or the account has none.
        /// </summary>
        public bool PasswordMatches { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is locked.
        /// </summary>
        public bool IsLocked { get; set; }
    }

    /// <summary>
    /// A role the signed-in user holds (the Acutis portal gives an account one role, so the list has one entry).
    /// </summary>
    public class RoleResult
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
    /// One entry of the menu of the signed-in role (ParishAcutis.ModuleFeature with the role's ParishAcutis.ModuleRight).
    /// </summary>
    public class MenuFeatureResult
    {
        /// <summary>
        /// Gets or sets the feature identifier (ParishAcutis.ModuleFeature.Id).
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the parent feature of a child entry, or null.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the menu title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 0 section header, 1 top item, 2 child of a group.
        /// </summary>
        public byte Kind { get; set; }

        /// <summary>
        /// Gets or sets the route of the page, or null for a header or a group.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the icon name, or null.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Gets or sets the display order.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the access of the role: 1 Read/Write, 2 Read Only.
        /// </summary>
        public byte AccessRight { get; set; }
    }

    /// <summary>
    /// What the sign-in procedure returns: the account (null when not found) and the menu of its role.
    /// </summary>
    public class AccountLookupResult
    {
        /// <summary>
        /// Gets or sets the account with its credentials, or null when no Acutis account matched.
        /// </summary>
        public AccountCredentialResult? Account { get; set; }

        /// <summary>
        /// Gets or sets the menu of the account's role.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// The session of a signed-in user: the user, the roles and the menu. Sent to the client without any credential.
    /// </summary>
    public class SessionResult
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public AccountBaseResult User { get; set; } = new();

        /// <summary>
        /// Gets or sets the roles the user holds (one for an Acutis account).
        /// </summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>
        /// Gets or sets the menu of the active role.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// A signed access token and its expiry.
    /// </summary>
    public class TokenResult
    {
        /// <summary>
        /// Gets or sets the signed JWT.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expiry time of the token (UTC).
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// The answer of a sign-in: the session and the access token.
    /// </summary>
    public class SignInResult: SessionResult
    {
        /// <summary>
        /// Gets or sets the signed JWT the client sends as the bearer token.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expiry time of the token (UTC).
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }
}
