namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Parish
{
    /// <summary>
    /// The columns every parish output shows: the identifier, the diocese, the code and the name. Never carries a password, a hash or an account identifier.
    /// </summary>
    public class ParishBaseResult
    {
        /// <summary>
        /// Gets or sets the parish identifier (dbo.Parish.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the diocese the parish belongs to.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the name of the diocese.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the parish (Customers Type): 1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed.
        /// </summary>
        public byte CustomersType { get; set; }

        /// <summary>
        /// Gets or sets the name of the parish priest, or null.
        /// </summary>
        public string? ParishPriest { get; set; }
    }

    /// <summary>
    /// One row of the parish list: the legacy grid columns (code, parish, diocese, start and establishment dates, mobile, address) plus the e-mail, the number
    /// of mission parishes and whether the parish is in use. Mapped by Dapper from result 1 of ParishAcutis.usp_Parish_Manage (ActionId 5).
    /// </summary>
    public class ParishListResult: ParishBaseResult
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
        /// Gets or sets the e-mail address of the parish office, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the number of mission parishes of the parish (they are administered in the Diocese portal).
        /// </summary>
        public int MissionParishCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the parish has mission parishes, a pastor or clergy, or accounts other than its administrator, so that a
        /// delete is refused (the grid disables the Delete action).
        /// </summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// One parish with its contact, address, logo flag, switch and the administrator's name, gender and e-mail, for the edit form. Never carries a password,
    /// a hash, the stored logo file name or the account identifier of the administrator. Mapped by Dapper from ParishAcutis.usp_Parish_Manage (ActionId 4),
    /// with its own row type (backend Dapper pitfall).
    /// </summary>
    public class ParishResult: ParishBaseResult
    {
        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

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
        /// Gets or sets the mobile number, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the landline number, or null.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the parish office, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the website address, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the online member registration link is enabled.
        /// </summary>
        public bool IsMemberRegistrationEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the parish has a logo (GetLogo then returns it).
        /// </summary>
        public bool HasLogo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether ParishPriest comes from the parish priest's account (dbo.Parish.PastorId, set on the Parish portal; script 643): the form
        /// then shows it read only, and an update saves that name.
        /// </summary>
        public bool IsParishPriestLinked { get; set; }

        /// <summary>
        /// Gets or sets the name of the parish priest (dbo.Parish.PastorId), or null when the parish has none (the parish priest is changed in the Diocese portal).
        /// </summary>
        public string? PastorName { get; set; }

        /// <summary>
        /// Gets or sets the names of the other pastors of the parish (dbo.ParishClergy RoleId 6), comma separated and ordered by name, or null when it has none (script 616).
        /// </summary>
        public string? PastorNames { get; set; }

        /// <summary>
        /// Gets or sets the number of mission parishes of the parish.
        /// </summary>
        public int MissionParishCount { get; set; }

        /// <summary>
        /// Gets or sets the number of associate and assistant pastors of the parish (the pastors of PastorNames are not counted).
        /// </summary>
        public int ClergyCount { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the administrator account, or null when the parish has none.
        /// </summary>
        public string? AdminEmail { get; set; }

        /// <summary>
        /// Gets or sets the first name of the administrator, or null when the parish has none.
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
    /// A diocese option of the parish form: the identifier, the code and the name.
    /// </summary>
    public class ParishDioceseOptionResult
    {
        /// <summary>
        /// Gets or sets the diocese identifier.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the diocese code, or null.
        /// </summary>
        public string? DioceseCode { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A person option of the parish form (a pastor or a priest of the diocese): the account identifier and the full name.
    /// </summary>
    public class ParishPersonOptionResult
    {
        /// <summary>
        /// Gets or sets the identifier of the person's account.
        /// </summary>
        public int PersonId { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string PersonName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the parish form: the dioceses, the active countries (with the flag that says whether the country has states), every active state with its
    /// country, and, for the chosen diocese only, the free pastors and the possible clergy. The country and state items are those of the diocese form.
    /// </summary>
    public class ParishOptionsResult
    {
        /// <summary>
        /// Gets or sets the dioceses that are not deleted, ordered by name.
        /// </summary>
        public List<ParishDioceseOptionResult> Dioceses { get; set; } = [];

        /// <summary>
        /// Gets or sets the active countries ordered by name.
        /// </summary>
        public List<CountryResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the active states ordered by name, each with its country.
        /// </summary>
        public List<DioceseStateOptionResult> States { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastors of the chosen diocese who can be given a parish (empty when no diocese was chosen): the list of both the Parish Priest and the
        /// Pastors selects of the form (script 616).
        /// </summary>
        public List<ParishPersonOptionResult> Pastors { get; set; } = [];

        /// <summary>
        /// Gets or sets the pastors, associate pastors and assistant pastors of the chosen diocese who can be put on a new parish (empty when no diocese was chosen).
        /// </summary>
        public List<ParishPersonOptionResult> Clergy { get; set; } = [];
    }

    /// <summary>
    /// One account of a parish: who the user is, the role and the status. The same columns as a portal user of a diocese. Never carries a password or a hash
    /// (the legacy grid showed the decrypted password).
    /// </summary>
    public class ParishUserResult: DioceseUserResult
    {
    }

    /// <summary>
    /// A page of the accounts of a parish with the names of the parish and its diocese (for the page title).
    /// </summary>
    public class ParishUserPageResult: PagedResult<ParishUserResult>
    {
        /// <summary>
        /// Gets or sets the name of the parish the users belong to.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the diocese of the parish.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The header row of the users action: the parish and the diocese the users belong to.
    /// </summary>
    public class ParishNameResult
    {
        /// <summary>
        /// Gets or sets the name of the parish.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the diocese of the parish.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_Parish_Manage.
    /// </summary>
    public class ParishSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a negative ParishSaveStatus
        /// (0 is NotFound).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the logo file the service must remove from the file folder after the action: the one an update replaced or removed, or the one of a
        /// deleted parish; null when nothing is to be removed.
        /// </summary>
        public string? PreviousLogoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_Parish_Manage (an add returns the new id when positive).
    /// </summary>
    public enum ParishSaveStatus
    {
        /// <summary>A parish or mission parish of the diocese has the same code.</summary>
        CodeExists = -1,

        /// <summary>A parish or mission parish has the same e-mail.</summary>
        EmailExists = -2,

        /// <summary>An account with the e-mail of the administrator exists.</summary>
        AdminEmailExists = -3,

        /// <summary>The diocese does not exist.</summary>
        InvalidDiocese = -4,

        /// <summary>The country does not exist or is not active.</summary>
        InvalidCountry = -5,

        /// <summary>The state does not exist, is not active or does not belong to the country.</summary>
        InvalidState = -6,

        /// <summary>The parish priest, a pastor or a clergy selection is not an active person of the diocese with the right role, a parish priest or pastor is not free, or a person is in two lists.</summary>
        InvalidClergy = -7,

        /// <summary>The parish still has mission parishes.</summary>
        HasMissionParishes = -9,

        /// <summary>The parish still has a pastor or clergy.</summary>
        HasClergy = -10,

        /// <summary>The parish still has accounts other than its administrator.</summary>
        HasUsers = -11,

        /// <summary>The country has states and no state was given (a state is required only for a country that has states).</summary>
        StateRequired = -12,

        /// <summary>The parish still has families or members (a delete answers this; -12 is the save outcome StateRequired).</summary>
        HasRecords = -13,

        /// <summary>The parish owns or houses a live institution of the register (dbo.Institution; script 808), so it cannot be deleted.</summary>
        HasInstitutions = -14,

        /// <summary>The parish does not exist (or is a mission parish).</summary>
        NotFound = 0,

        /// <summary>The parish was updated or deleted.</summary>
        Done = 1
    }
}
