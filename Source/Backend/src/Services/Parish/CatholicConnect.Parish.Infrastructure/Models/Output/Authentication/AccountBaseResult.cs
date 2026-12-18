namespace CatholicConnect.Parish.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The signed-in user as the client sees it: identity, parish, diocese and the role the session works with. Never carries a password.
    /// Mapped by Dapper from result 1 of Parish.usp_Authentication_GetUser (through AccountCredentialResult) and written into the JWT claims.
    /// </summary>
    public class AccountBaseResult
    {
        /// <summary>
        /// Gets or sets the account identifier (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the parish of the account belongs to.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish of the account (dbo.UserDetails.ParishId); every query of the session is limited to it.
        /// </summary>
        public int ParishId { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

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
        /// Gets or sets the role the session works with.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of that role.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// An account as the sign-in check needs it: the client-visible columns plus the outcome of the password check and the account state.
    /// Stays inside the service: the answer to the client is an AccountBaseResult.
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

        /// <summary>
        /// Gets or sets a value indicating whether the account belongs to a member under 18 (script 936), who may not sign in: IsActive is then false too.
        /// </summary>
        public bool IsUnderAge { get; set; }
    }

    /// <summary>
    /// A role the account holds (result 2 of Parish.usp_Authentication_GetUser).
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
    /// One entry of the menu of the active role (result 3 of Parish.usp_Authentication_GetUser; Parish.ModuleFeature with the right).
    /// </summary>
    public class MenuFeatureResult
    {
        /// <summary>
        /// Gets or sets the feature identifier (Parish.ModuleFeature.Id).
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the parent feature of a child entry, or null.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the menu text.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 0 section header, 1 top item, 2 child.
        /// </summary>
        public byte Kind { get; set; }

        /// <summary>
        /// Gets or sets the route of the page, or null for a header or a group.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the lucide icon name of a top item, or null.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Gets or sets the position in the menu.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the access of the role: 1 Read/Write, 2 Read Only.
        /// </summary>
        public byte AccessRight { get; set; }
    }

    /// <summary>
    /// What Parish.usp_Authentication_GetUser returns: the account (null when not found), its held roles and its menu.
    /// </summary>
    public class AccountLookupResult
    {
        /// <summary>
        /// Gets or sets the account, or null when no account matched.
        /// </summary>
        public AccountCredentialResult? Account { get; set; }

        /// <summary>
        /// Gets or sets the roles the account holds.
        /// </summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>
        /// Gets or sets the menu of the active role.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// The session as the client keeps it: the user, the roles the user can switch to and the menu with its rights.
    /// </summary>
    public class SessionResult
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public AccountBaseResult User { get; set; } = new();

        /// <summary>
        /// Gets or sets the roles the user holds.
        /// </summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>
        /// Gets or sets the menu of the active role.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// A signed access token and the moment it stops being valid (UTC).
    /// </summary>
    public class TokenResult
    {
        /// <summary>
        /// Gets or sets the JWT.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expiry time in UTC.
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// The answer of a sign-in or role switch: the session plus its access token.
    /// </summary>
    public class SignInResult: SessionResult
    {
        /// <summary>
        /// Gets or sets the JWT the client sends as the bearer token.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the expiry time of the token in UTC.
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// The answer of a sign-in from the CFR app hub: the session and token of a sign-in plus the values the CFR App Switcher widget reads.
    /// </summary>
    public class LaunchSignInResult: SignInResult
    {
        /// <summary>
        /// Gets or sets the identifier of the person in CFR.
        /// </summary>
        public Guid CfrUserId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address CFR proved for the person.
        /// </summary>
        public string CfrEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CFR user token the widget sends to CFR.
        /// </summary>
        public string CfrLaunchToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of this product in CFR, so the widget does not offer the current app.
        /// </summary>
        public Guid CfrProductId { get; set; }

        /// <summary>
        /// Gets or sets the address to open instead (the Diocese app, for a launch that named a diocese); null when the person stays here.
        /// When it is set, no session or token is issued here and the launch code is not spent.
        /// </summary>
        public string? RedirectUrl { get; set; }
    }
}
