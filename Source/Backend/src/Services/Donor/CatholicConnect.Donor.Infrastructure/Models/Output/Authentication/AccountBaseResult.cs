namespace CatholicConnect.Donor.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// An organisation: its id and name. The organisations an Admin chooses from (result 3 of Donor.usp_Authentication_GetUser) and the
    /// organisations open for public sign-up (Donor.usp_Registration_Manage ActionId 1).
    /// </summary>
    public class OrganizationResult
    {
        /// <summary>
        /// Gets or sets the organisation identifier (dbo.Organizations.OrganizationId).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The signed-in user as the client sees it: identity, the role the session works with and the organisation it is scoped to. Never
    /// carries a password. Mapped by Dapper from result 1 of Donor.usp_Authentication_GetUser (through AccountCredentialResult) and written
    /// into the JWT claims.
    /// </summary>
    public class AccountBaseResult: OrganizationResult
    {
        /// <summary>
        /// Gets or sets the account identifier (dbo.UserDetails.UserId).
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
        /// Gets or sets the role the session works with: 2 Admin, 3 Donor (1 SuperAdmin was retired by script 070); 0 when the account may not sign in.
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
        /// Server by dbo.fn_PasswordMatches); false when no password was given.
        /// </summary>
        public bool PasswordMatches { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether every membership of the account has its access switched off (the legacy deactivated account).
        /// </summary>
        public bool IsDeactivated { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account holds a role it may work with now (a membership of an
        /// organisation with an active Donor licence; a SuperAdmin membership grants nothing since script 070).
        /// </summary>
        public bool CanSignIn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account works as Admin in several organisations and none was chosen yet.
        /// </summary>
        public bool RequiresOrganization { get; set; }
    }

    /// <summary>
    /// A role the account holds (result 2 of Donor.usp_Authentication_GetUser).
    /// </summary>
    public class RoleResult
    {
        /// <summary>
        /// Gets or sets the role identifier: 2 Admin, 3 Donor (1 SuperAdmin was retired by script 070).
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One entry of the menu of the active role (result 4 of Donor.usp_Authentication_GetUser; a row of Donor.Menu_List).
    /// </summary>
    public class MenuFeatureResult
    {
        /// <summary>
        /// Gets or sets the entry identifier (Donor.Menu_List.Menu_Id).
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the parent group of a child entry, or null.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the menu text.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind, as the shared app reads it: 1 top item (a link, or a group when it has no route), 2 child of a group.
        /// </summary>
        public byte Kind { get; set; }

        /// <summary>
        /// Gets or sets the route of the page, or null for a group.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the lucide icon name, or null.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Gets or sets the position in the menu.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the access of the role to the entry: always 1 (Read/Write), because the menu is per role and has no per-entry right.
        /// </summary>
        public byte AccessRight { get; set; }
    }

    /// <summary>
    /// What Donor.usp_Authentication_GetUser returns: the account (null when not found), its held roles, the organisations to choose from and its menu.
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
        /// Gets or sets the organisations an Admin must choose from; empty when no choice is needed.
        /// </summary>
        public List<OrganizationResult> Organizations { get; set; } = [];

        /// <summary>
        /// Gets or sets the menu of the active role.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// The session as the client keeps it: the user, the roles the user can switch to, the menu, and the organisation choice an Admin still has to make.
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
        /// Gets or sets the menu of the active role; empty while an organisation must be chosen.
        /// </summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];

        /// <summary>
        /// Gets or sets the organisations an Admin must choose from; empty otherwise.
        /// </summary>
        public List<OrganizationResult> Organizations { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether an organisation must be chosen (SelectOrganization) before the app can be used.
        /// </summary>
        public bool RequiresOrganization { get; set; }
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
    /// The answer of a sign-in, an organisation choice or a role switch: the session plus its access token.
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
        /// Gets or sets the address of the other app (opened from CFR) when the person signed in to that one last; null when the person stays here.
        /// When it is set, no session or token is issued here: the browser goes to this address, and the other app signs the person in.
        /// </summary>
        public string? RedirectUrl { get; set; }
    }

    /// <summary>
    /// The account a reset token belongs to (Donor.usp_PasswordReset_Manage ActionId 1 and 2); used to address the reset mail.
    /// </summary>
    public class PasswordResetUserResult
    {
        /// <summary>
        /// Gets or sets the account identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name, for the greeting of the mail.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address the reset link is sent to.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }
}
