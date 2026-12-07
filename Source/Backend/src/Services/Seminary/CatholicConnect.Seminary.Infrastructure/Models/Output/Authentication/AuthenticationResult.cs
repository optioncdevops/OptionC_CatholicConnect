namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The columns every account answer of the Seminary Portal shows: the Seminary.UserAccount identity and name.
    /// </summary>
    public class AccountBaseResult
    {
        /// <summary>Gets or sets the Seminary.UserAccount identifier of the account (the portal login).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name (empty when none is recorded).</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail, which is also the sign-in name.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// An account read for the sign-in or the access check (Seminary.usp_Authentication_Manage action 1). Never leaves the service: the password flag is internal.
    /// </summary>
    public class AccountCredentialResult: AccountBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the typed password is the account's password (always false when no password was given).</summary>
        public bool PasswordMatches { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active (Seminary.UserAccount.IsActive).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked (Seminary.UserAccount.IsLocked).</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets the number of seminaries the account may enter today (staff and seminarian memberships of active seminaries).</summary>
        public int MembershipCount { get; set; }
    }

    /// <summary>
    /// A seminary the signed-in person may enter (action 2): the Choose Seminary cards and the seminary switcher.
    /// </summary>
    public class SeminaryChoiceResult
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int SeminaryId { get; set; }

        /// <summary>Gets or sets the seminary name.</summary>
        public string SeminaryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the seminary type: 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary.</summary>
        public byte SeminaryType { get; set; }

        /// <summary>Gets or sets the city of the seminary.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state of the seminary (empty when none is recorded).</summary>
        public string StateName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner of the seminary: the diocese or the congregation.</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person's role in the seminary: 1 Staff, 2 Seminarian (SeminaryPortalRole).</summary>
        public byte PortalRole { get; set; }

        /// <summary>Gets or sets the Seminary.Staff row of a staff member, or null for a seminarian.</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the Seminary.Seminarian row of a seminarian, or null for staff.</summary>
        public int? SeminarianId { get; set; }
    }

    /// <summary>
    /// The membership of the signed-in person in one seminary with the right on one feature (action 3), read fresh on every guarded request.
    /// </summary>
    public class MembershipAccessResult
    {
        /// <summary>Gets or sets the Seminary.Seminary identifier.</summary>
        public int SeminaryId { get; set; }

        /// <summary>Gets or sets the seminary name.</summary>
        public string SeminaryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person's role in the seminary: 1 Staff, 2 Seminarian (SeminaryPortalRole).</summary>
        public byte PortalRole { get; set; }

        /// <summary>Gets or sets the Seminary.Staff row of a staff member, or null for a seminarian.</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the Seminary.Seminarian row of a seminarian, or null for staff.</summary>
        public int? SeminarianId { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff member holds the Admin role.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff member holds the Formator role.</summary>
        public bool IsFormator { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff member holds the Faculty role.</summary>
        public bool IsFaculty { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff member is the Administrator (the first Admin, with full permissions).</summary>
        public bool IsAdministrator { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Administration permission group.</summary>
        public bool HasAdministration { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Formation Decisions permission group.</summary>
        public bool HasFormationDecisions { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff member holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets the right on the asked feature: 1 Read/Write, 2 Read Only, 0 Deny (AccessRight).</summary>
        public byte AccessRight { get; set; }
    }

    /// <summary>
    /// One entry of the menu of the entered seminary (action 4), in the shape of the menu of the other portals.
    /// </summary>
    public class MenuEntryResult
    {
        /// <summary>Gets or sets the Seminary.ModuleFeature identifier.</summary>
        public int FeatureId { get; set; }

        /// <summary>Gets or sets the parent entry of a child (the Administration group), or null for a top entry.</summary>
        public int? ParentId { get; set; }

        /// <summary>Gets or sets the menu text.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind: 0 section header, 1 top item, 2 child of a group.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the route of the page, or null for a group.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the icon name, or null.</summary>
        public string? Icon { get; set; }

        /// <summary>Gets or sets the position in the menu.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets the right on the entry: 1 Read/Write, 2 Read Only (entries without a right are not sent).</summary>
        public byte AccessRight { get; set; }
    }

    /// <summary>
    /// The signed-in person as the app shows them, in the entered seminary (no seminary yet: SeminaryId 0).
    /// </summary>
    public class SessionUserResult: AccountBaseResult
    {
        /// <summary>Gets or sets the entered seminary, or 0 when the person has not chosen one yet.</summary>
        public int SeminaryId { get; set; }

        /// <summary>Gets or sets the name of the entered seminary (empty before a choice).</summary>
        public string SeminaryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role in the entered seminary: 1 Staff, 2 Seminarian, 0 before a choice.</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the Seminary.Staff row, or 0.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the Seminary.Seminarian row, or 0.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the role names the person holds in the entered seminary (Admin, Formator, Faculty or Seminarian), for the profile menu.</summary>
        public List<string> RoleNames { get; set; } = [];

        /// <summary>Gets or sets the Admin permission groups the person holds (Administration, Formation Decisions).</summary>
        public List<string> PermissionGroups { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }
    }

    /// <summary>
    /// The session of the signed-in person: the user, the menu of the entered seminary and the seminaries the person may enter.
    /// </summary>
    public class SessionResult
    {
        /// <summary>Gets or sets the signed-in person.</summary>
        public SessionUserResult User { get; set; } = new();

        /// <summary>Gets or sets the menu of the entered seminary (empty before a choice).</summary>
        public List<MenuEntryResult> Menu { get; set; } = [];

        /// <summary>Gets or sets every seminary the person may enter.</summary>
        public List<SeminaryChoiceResult> Seminaries { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the person must choose a seminary before entering (linked to two or more and none chosen yet).</summary>
        public bool NeedsChoice { get; set; }
    }

    /// <summary>
    /// The answer of a sign-in or a seminary choice: the session and the new access token.
    /// </summary>
    public class SignInResult: SessionResult
    {
        /// <summary>Gets or sets the bearer token of the Seminary Portal.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry time of the token in UTC.</summary>
        public DateTime ExpiresAt { get; set; }
    }

    /// <summary>
    /// A signed access token and its expiry, as IJwtTokenGenerator returns it.
    /// </summary>
    public class TokenResult
    {
        /// <summary>Gets or sets the signed token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry time in UTC.</summary>
        public DateTime ExpiresAt { get; set; }
    }
}
