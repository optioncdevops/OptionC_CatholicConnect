namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Diocese
{
    /// <summary>
    /// The columns every diocese output shows: the identifier, the code and the name. Never carries a password, a hash or an account identifier.
    /// </summary>
    public class DioceseBaseResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier (dbo.Diocese.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the diocese code, or null for a diocese made without one.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the diocese (Customers Type): 1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed.
        /// </summary>
        public byte CustomersType { get; set; }

        /// <summary>
        /// Gets or sets the bishop's name, or null.
        /// </summary>
        public string? BishopName { get; set; }
    }

    /// <summary>
    /// One row of the diocese list: the legacy grid columns (code, name, start and establishment dates, mobile, address) plus the closed flag, the
    /// e-mail and whether the diocese is in use. Mapped by Dapper from result 1 of ParishAcutis.usp_Diocese_Manage (ActionId 5).
    /// </summary>
    public class DioceseListResult: DioceseBaseResult
    {
        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the mobile number, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the diocese, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese is temporarily closed.
        /// </summary>
        public bool IsClosed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese has parishes, vicariates or users other than its administrator, so that a delete is
        /// refused (the grid disables the Delete action).
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One diocese with the contact, address, logo flag and the administrator's name, gender and e-mail, for the edit form. Never carries a password,
    /// a hash, the stored logo file name or the account identifier of the administrator. Mapped by Dapper from ParishAcutis.usp_Diocese_Manage
    /// (ActionId 4), with its own row type (backend Dapper pitfall).
    /// </summary>
    public class DioceseResult: DioceseBaseResult
    {
        /// <summary>
        /// Gets or sets the motto, or null.
        /// </summary>
        public string? Motto { get; set; }

        /// <summary>
        /// Gets or sets the start date, or null.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date, or null.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state identifier, or null.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country identifier, or null.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the diocese, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the mobile number, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the landline number, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the fax number, or null.
        /// </summary>
        public string? Fax { get; set; }

        /// <summary>
        /// Gets or sets the website address, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese is temporarily closed.
        /// </summary>
        public bool IsClosed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the diocese has a logo (GetLogo then returns it).
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether BishopName comes from an account (the profile's bishop, dbo.Diocese.BishopId, else an active Bishop-role account of the
        /// diocese; script 643): the form then shows it read only, and an update saves that name.
        /// </summary>
        public bool IsBishopLinked { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the administrator account, or null when the diocese has none.
        /// </summary>
        public string? AdminEmail { get; set; }

        /// <summary>
        /// Gets or sets the first name of the administrator, or null when the diocese has none.
        /// </summary>
        public string? AdminFirstName { get; set; }

        /// <summary>
        /// Gets or sets the last name of the administrator.
        /// </summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender of the administrator: 0 male, 1 female, or null.
        /// </summary>
        public byte? AdminGender { get; set; }
    }

    /// <summary>
    /// A state option of the diocese form: the state with the country it belongs to, so the form can filter the list by the selected country.
    /// </summary>
    public class DioceseStateOptionResult
    {
        /// <summary>
        /// Gets or sets the state identifier (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the country identifier the state belongs to.
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string StateName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the diocese form: the active countries (with the flag that says whether the country has states) and every active state.
    /// </summary>
    public class DioceseOptionsResult
    {
        /// <summary>
        /// Gets or sets the active countries ordered by name.
        /// </summary>
        public List<CountryResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active states ordered by name, each with its country.
        /// </summary>
        public List<DioceseStateOptionResult> States { get; set; } = [];
    }

    /// <summary>
    /// One portal user of a diocese: who the user is, the role and the status. Never carries a password or a hash (the legacy grid showed the
    /// decrypted password).
    /// </summary>
    public class DioceseUserResult
    {
        /// <summary>
        /// Gets or sets the user identifier (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role identifier.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the role name.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is locked.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is the administrator account of the diocese.
        /// </summary>
        public bool IsAdministrator { get; set; }
    }

    /// <summary>
    /// A page of the portal users of a diocese with the name of the diocese (for the page title).
    /// </summary>
    public class DioceseUserPageResult: PagedResult<DioceseUserResult>
    {
        /// <summary>
        /// Gets or sets the name of the diocese the users belong to.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The header row of the users action: the diocese the users belong to.
    /// </summary>
    public class DioceseNameResult
    {
        /// <summary>
        /// Gets or sets the name of the diocese.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_Diocese_Manage.
    /// </summary>
    public class DioceseSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a negative DioceseSaveStatus
        /// (0 is NotFound).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the logo file the service must remove from the file folder after the action: the one an update replaced or removed, or the
        /// one of a deleted diocese; null when nothing is to be removed.
        /// </summary>
        public string? PreviousLogoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_Diocese_Manage (an add returns the new id when positive).
    /// </summary>
    public enum DioceseSaveStatus
    {
        /// <summary>A diocese with the same code exists.</summary>
        CodeExists = -1,

        /// <summary>A diocese with the same name exists.</summary>
        NameExists = -2,

        /// <summary>An account with the e-mail of the administrator exists.</summary>
        AdminEmailExists = -3,

        /// <summary>The country does not exist or is not active.</summary>
        InvalidCountry = -4,

        /// <summary>The state does not belong to the country.</summary>
        InvalidState = -5,

        /// <summary>The country has states and none was given.</summary>
        StateRequired = -6,

        /// <summary>The diocese still has parishes, vicariates or users other than its administrator.</summary>
        InUse = -7,

        /// <summary>The diocese does not exist.</summary>
        NotFound = 0,

        /// <summary>The diocese was updated or deleted.</summary>
        Done = 1
    }
}
