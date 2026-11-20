namespace CatholicConnect.Diocese.Infrastructure.Models.Output.CongregationPortal
{
    /// <summary>
    /// The columns every output of a Congregation portal account shows: names, e-mail, role, province and house.
    /// </summary>
    public class CongregationAccountBaseResult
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
    public class CongregationAccountResult: CongregationAccountBaseResult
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
    /// The account read for a sign-in, a profile or an access check (dbo.usp_CongregationAuthentication_Manage ActionId 1): the account plus the outcome of the password check made
    /// in SQL Server and the state flags. Never sent to the client.
    /// </summary>
    public class CongregationCredentialResult: CongregationAccountResult
    {
        /// <summary>Gets or sets a value indicating whether the typed password is exactly the account's password.</summary>
        public bool PasswordMatches { get; set; }

        /// <summary>Gets or sets a value indicating whether the account and its congregation row are active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked.</summary>
        public bool IsLocked { get; set; }
    }

    /// <summary>
    /// The answer of CongregationAuthentication/SignIn: the bearer token of the Congregation scheme, its expiry and the account.
    /// </summary>
    public class CongregationSignInResult
    {
        /// <summary>Gets or sets the JWT the portal sends as the bearer token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry time of the token in UTC.</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Gets or sets the signed-in account.</summary>
        public CongregationAccountResult User { get; set; } = new();
    }

    /// <summary>
    /// The account a forgot-password request found (dbo.usp_CongregationPasswordReset_Manage ActionId 1): the receiver of the reset mail.
    /// </summary>
    public class CongregationResetUserResult
    {
        /// <summary>Gets or sets the account identifier.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name for the greeting of the mail.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address the link is sent to.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The counts of PortalDashboard/GetDashboard in the token's scope (dbo.usp_CongregationPortal_Manage ActionId 1).
    /// </summary>
    public class PortalDashboardResult
    {
        /// <summary>Gets or sets the number of dioceses where the congregation is present (active presences).</summary>
        public int DioceseCount { get; set; }

        /// <summary>Gets or sets the number of active houses.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of live members (status Active to Exclaustrated); a Local Superior: the current residents of the house.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of members in formation (the RC3 rule).</summary>
        public int InFormationCount { get; set; }

        /// <summary>Gets or sets the number of members away now.</summary>
        public int AwayNowCount { get; set; }

        /// <summary>Gets or sets the number of members whose expected return date has passed.</summary>
        public int OverdueCount { get; set; }

        /// <summary>Gets or sets the number of proposals waiting for a diocese's approval (0 until RC8).</summary>
        public int PendingApprovalCount { get; set; }
    }

    /// <summary>
    /// One row of PortalPresence/GetPresences: a diocese where the congregation is present (dbo.usp_CongregationPortal_Manage ActionId 2).
    /// </summary>
    public class PortalPresenceListResult
    {
        /// <summary>Gets or sets the presence identifier (dbo.CongregationPresence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the diocese.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the province of the presence, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the name of the province, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the arrival date, or null.</summary>
        public DateTime? ArrivedOn { get; set; }

        /// <summary>Gets or sets the status (1 Present, 2 Withdrawn).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the end of the agreement with the diocese, or null.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the number of houses of the presence.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of members of the presence.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of members away now.</summary>
        public int AwayNowCount { get; set; }
    }

    /// <summary>
    /// The answer of PortalPresence/GetPresence: the list columns plus the details the diocese keeps (dbo.usp_CongregationPortal_Manage ActionId 3). Read only in the portal.
    /// </summary>
    public class PortalPresenceResult: PortalPresenceListResult
    {
        /// <summary>Gets or sets the withdrawal date, or null.</summary>
        public DateTime? WithdrawnOn { get; set; }

        /// <summary>Gets or sets the date the agreement was signed, or null.</summary>
        public DateTime? AgreementSignedOn { get; set; }

        /// <summary>Gets or sets the contact person in the diocese, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the notes of the diocese, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the number of open parish links.</summary>
        public int ParishCount { get; set; }
    }

    /// <summary>
    /// One row of a fixed lookup for a select (a house type).
    /// </summary>
    public class PortalLookupOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A house for a select: the identifier and name, plus its presence and diocese (the portal spans several dioceses).
    /// </summary>
    public class PortalHouseOptionResult: PortalLookupOptionResult
    {
        /// <summary>Gets or sets the presence of the house.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the name of the diocese of the presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish for a picker: the identifier, the name and the city.
    /// </summary>
    public class PortalParishOptionResult: PortalLookupOptionResult
    {
        /// <summary>Gets or sets the city of the parish, or null.</summary>
        public string? City { get; set; }
    }

    /// <summary>
    /// The answer of PortalHouse/GetHouseOptions (dbo.usp_CongregationPortal_Manage ActionId 4): the house types, the houses in scope and the parishes of a presence's diocese.
    /// </summary>
    public class PortalHouseOptionsResult
    {
        /// <summary>Gets or sets the active house types.</summary>
        public IReadOnlyList<PortalLookupOptionResult> HouseTypes { get; set; } = [];

        /// <summary>Gets or sets the active houses in scope (of the presence when one was given).</summary>
        public IReadOnlyList<PortalHouseOptionResult> Houses { get; set; } = [];

        /// <summary>Gets or sets at most 20 parishes of the presence's diocese matching the search; empty without a presence.</summary>
        public IReadOnlyList<PortalParishOptionResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// One account of PortalUser/GetUsers and the answer of PortalUser/GetUser (dbo.usp_CongregationUser_Manage ActionIds 4 and 5; same columns, one class).
    /// </summary>
    public class PortalUserResult: CongregationAccountBaseResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the house, or null.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the diocese of the house's presence, or null for a Provincial.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account may sign in.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the time of the last sign-in in UTC, or null.</summary>
        public DateTime? LastSignInAt { get; set; }
    }
}
