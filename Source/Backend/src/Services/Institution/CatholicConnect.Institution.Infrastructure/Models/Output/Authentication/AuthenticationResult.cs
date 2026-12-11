namespace CatholicConnect.Institution.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The columns every output of an Institution portal account shows: the account and its names.
    /// </summary>
    public class AccountBaseResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address (the login).</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The account with its state flags. Never sent to the client.
    /// </summary>
    public class AccountStateResult: AccountBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the account (and, for an account in an institution, its row and the institution) is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked.</summary>
        public bool IsLocked { get; set; }
    }

    /// <summary>
    /// The account read for a sign-in or by its id (Institution.usp_Authentication_Manage ActionId 1): the account, the outcome of the password check made in SQL Server and the
    /// state flags. Never sent to the client.
    /// </summary>
    public class AccountCredentialResult: AccountStateResult
    {
        /// <summary>Gets or sets a value indicating whether the typed password is exactly the account's password.</summary>
        public bool PasswordMatches { get; set; }
    }

    /// <summary>
    /// The account in one institution (Institution.usp_Authentication_Manage ActionId 3): the row the session, the token and every access check are built from. Never sent to the
    /// client as such.
    /// </summary>
    public class AccountInstitutionResult: AccountStateResult
    {
        /// <summary>Gets or sets the role of the account in the institution (1 Institution Admin, 2 Staff).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the Institution.InstitutionUser row.</summary>
        public int InstitutionUserId { get; set; }

        /// <summary>Gets or sets the staff row the access comes from, or null.</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the name of the institution.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type of the institution (dbo.InstitutionType.Id).</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese the institution lies in.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One institution the account may open (Institution.usp_Authentication_Manage ActionId 2): a row of the Choose Your Institution list (IN19).
    /// </summary>
    public class InstitutionOptionResult
    {
        /// <summary>Gets or sets the institution (send it to SelectInstitution).</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the name of the institution.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of its type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the diocese the institution lies in.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role of the account there (1 Institution Admin, 2 Staff).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the name of the role ("Institution Admin" or "Staff").</summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The signed-in account as the sign-in and the session answer it (the shape of the other portals' session user: roleId and roleName), with the institution it is in.
    /// </summary>
    public class SessionUserResult: AccountBaseResult
    {
        /// <summary>Gets or sets the role in the institution (1 Institution Admin, 2 Staff; 0 before an institution is chosen).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the name of the role (empty before an institution is chosen).</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the institution the token is for (0 before an institution is chosen).</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the name of the institution.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type of the institution.</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese the institution lies in.</summary>
        public string InstitutionDioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation name the shared portal header shows: the institution name. The shared frontend session (rule F-15) reads the organisation of every
        /// portal from <c>dioceseName</c> (<c>parishName ?? dioceseName</c>), so the institution name travels under this name too (as the Congregation portal does).
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A role the account holds in its institution (always one).
    /// </summary>
    public class RoleResult
    {
        /// <summary>Gets or sets the role identifier (1 Institution Admin, 2 Staff).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string RoleName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The session of the signed-in account (Authentication/GetSession): the user, its role and the menu of the account in its institution.
    /// </summary>
    public class SessionResult
    {
        /// <summary>Gets or sets the signed-in account.</summary>
        public SessionUserResult User { get; set; } = new();

        /// <summary>Gets or sets the roles of the account: its one role in the institution (empty before an institution is chosen).</summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the menu (empty before an institution is chosen).</summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// The answer of SignIn, SelectInstitution (and the base of the CFR launch answer): the session, the access token and its expiry, and the Choose Your Institution list when the
    /// account must choose first (IN19).
    /// </summary>
    public class SignInResult: SessionResult
    {
        /// <summary>Gets or sets the access token (audience JWTSetting:Audience of the Institution API). Before a choice it is the choice token (InstitutionId 0): it only opens
        /// GetInstitutions and SelectInstitution.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry of the token (UTC).</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the account holds several institutions and must choose one (Choose Your Institution) before the portal opens.</summary>
        public bool RequiresInstitutionChoice { get; set; }

        /// <summary>Gets or sets the institutions the account may open (filled only when RequiresInstitutionChoice is true).</summary>
        public List<InstitutionOptionResult> Institutions { get; set; } = [];
    }

    /// <summary>
    /// The answer of AuthenticateLaunch: the sign-in answer plus the values the CFR App Switcher widget needs.
    /// </summary>
    public class LaunchSignInResult: SignInResult
    {
        /// <summary>Gets or sets the identifier of the person in CFR.</summary>
        public Guid CfrUserId { get; set; }

        /// <summary>Gets or sets the e-mail address CFR proved.</summary>
        public string CfrEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the CFR user token the App Switcher widget sends back to CFR.</summary>
        public string CfrLaunchToken { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of this product in CFR.</summary>
        public Guid CfrProductId { get; set; }
    }

    /// <summary>
    /// The account a forgot-password request found (Institution.usp_PasswordReset_Manage ActionId 1): the receiver of the mail.
    /// </summary>
    public class ResetUserResult
    {
        /// <summary>Gets or sets the account identifier.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name for the greeting of the mail.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address the link is sent to.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// A signed access token and the moment it stops being valid (UTC).
    /// </summary>
    public class TokenResult
    {
        /// <summary>Gets or sets the JWT.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry time in UTC.</summary>
        public DateTime ExpiresAt { get; set; }
    }
}
