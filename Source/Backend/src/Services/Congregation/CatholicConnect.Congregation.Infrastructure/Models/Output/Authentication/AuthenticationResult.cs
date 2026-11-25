namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The columns every output of a Congregation portal account shows: names, e-mail, role, province and house.
    /// </summary>
    public class AccountBaseResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address (the login).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the portal role (1 Provincial, 2 Local Superior).</summary>
        public int Role { get; set; }

        /// <summary>Gets or sets the province of the account, or null for every presence of the congregation.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the name of the province, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the house of a Local Superior, or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the name of the house, or null.</summary>
        public string? HouseName { get; set; }
    }

    /// <summary>
    /// A Congregation portal account as the portal shows it: the "user" of the sign-in answer and the answer of CongregationAuthentication/GetProfile (README section 10.2).
    /// </summary>
    public class AccountResult: AccountBaseResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the congregation of the account.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the name of the congregation.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type of the congregation (1 Men, 2 Women).</summary>
        public int CongregationType { get; set; }
    }

    /// <summary>
    /// The account read for a sign-in, a profile or an access check (Congregation.usp_Authentication_Manage ActionId 1): the account plus the outcome of the password check made
    /// in SQL Server and the state flags. Never sent to the client.
    /// </summary>
    public class AccountCredentialResult: AccountResult
    {
        /// <summary>Gets or sets a value indicating whether the typed password is exactly the account's password.</summary>
        public bool PasswordMatches { get; set; }

        /// <summary>Gets or sets a value indicating whether the account and its congregation row are active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked.</summary>
        public bool IsLocked { get; set; }
    }

    /// <summary>
    /// The signed-in account as the sign-in and the session answer it (the shape of the other portals' session user: roleId and roleName), with the congregation, province and
    /// house of the account.
    /// </summary>
    public class SessionUserResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the portal role (1 Provincial, 2 Local Superior).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the name of the portal role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the congregation of the account.</summary>
        public int CongregationId { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the congregation type (1 Men, 2 Women).</summary>
        public int CongregationType { get; set; }

        /// <summary>Gets or sets the province of the account, or null for every presence of the congregation.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the province name.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the house of a Local Superior, or null for a Provincial.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the house name.</summary>
        public string? HouseName { get; set; }

        /// <summary>
        /// Gets or sets the organisation name the shared portal header shows: the congregation name. The shared frontend session (rule F-15) reads the organisation of
        /// every portal from <c>dioceseName</c> (<c>parishName ?? dioceseName</c>), so the congregation name travels under this name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The session of the signed-in account (Authentication/GetSession): the user, its one role and the menu of that role (Congregation.ModuleFeature with the right).
    /// </summary>
    public class SessionResult
    {
        /// <summary>Gets or sets the signed-in account.</summary>
        public SessionUserResult User { get; set; } = new();

        /// <summary>Gets or sets the roles of the account: always its one portal role (a congregation account has no role switch).</summary>
        public List<RoleResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the menu of the role.</summary>
        public List<MenuFeatureResult> Menu { get; set; } = [];
    }

    /// <summary>
    /// The answer of Authentication/SignIn: the session, the Congregation access token and its expiry.
    /// </summary>
    public class SignInResult: SessionResult
    {
        /// <summary>Gets or sets the access token (the audience JWTSetting:Audience of the Congregation API).</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry of the token (UTC).</summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// The account a forgot-password request found (Congregation.usp_PasswordReset_Manage ActionId 1): the receiver of the reset mail.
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
    /// A role the account holds (the one portal role of the account).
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
    /// One entry of the menu of the active role (action 2 of Congregation.usp_ModuleRight_Manage: Congregation.ModuleFeature with the right).
    /// </summary>
    public class MenuFeatureResult
    {
        /// <summary>
        /// Gets or sets the feature identifier (Congregation.ModuleFeature.Id).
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
}
