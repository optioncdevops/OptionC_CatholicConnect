namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The columns a row of the staff directory and the staff member of the edit form share: the account id, the names, the mobile number and the status.
    /// </summary>
    public class StaffBaseResult
    {
        /// <summary>
        /// Gets or sets the account id (dbo.UserDetails.Id; the id Edit and Delete use).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the staff directory (Diocese.usp_Staff_Manage ActionId 5, script 493): every diocese-portal account of the diocese, the administrator and the staff, with the role. A
    /// different class from the detail row on purpose: Dapper caches the parameter reader per result type, so a list row and a detail row of one procedure must not share a class.
    /// </summary>
    public class StaffSummaryResult: StaffBaseResult
    {
        /// <summary>
        /// Gets or sets the staff code, or null for an account without a staff record (the administrator, a migrated diocese user).
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail, or null for an account that has none.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the name of the primary role (dbo.Role.Name), or null when the role is missing.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is the administrator of the diocese (dbo.Diocese.AdminUserId).
        /// </summary>
        public bool IsAdministrator { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account has a live staff record (Diocese.Staff): only then can it be edited or deleted on the Staff screens.
        /// </summary>
        public bool HasStaffRecord { get; set; }
    }

    /// <summary>
    /// The staff member of the edit form (Diocese.usp_Staff_Manage ActionId 4, first result set): the shared columns plus the code, the account, profile and address columns. The password is
    /// never part of it.
    /// </summary>
    public class StaffResult: StaffBaseResult
    {
        /// <summary>
        /// Gets or sets the staff code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the login e-mail.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender (0 Male, 1 Female), or null.
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets the primary role id.
        /// </summary>
        public int PrimaryRoleId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is locked out.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets the parish the staff member works at, or null.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the prefix id, or null.
        /// </summary>
        public int? PrefixId { get; set; }

        /// <summary>
        /// Gets or sets the middle name.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the birth date.
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Gets or sets the blood group id.
        /// </summary>
        public int? BloodGroupId { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail.
        /// </summary>
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the mission parish id.
        /// </summary>
        public int? MissionParishId { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets address line 2.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state id.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country id.
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the physical address.
        /// </summary>
        public bool MailingSameAsAddress { get; set; }

        /// <summary>
        /// Gets or sets mailing address line 1.
        /// </summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets mailing address line 2.
        /// </summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the mailing city.
        /// </summary>
        public string? MailingCity { get; set; }

        /// <summary>
        /// Gets or sets the mailing state id.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the mailing zip code.
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the mailing country id.
        /// </summary>
        public int? MailingCountryId { get; set; }

        /// <summary>
        /// Gets or sets the stored photo file name; never serialised (the client only learns HasPhoto).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? PhotoFileName { get; set; }

        /// <summary>
        /// Gets a value indicating whether the staff member has a photo.
        /// </summary>
        public bool HasPhoto => PhotoFileName is not null;

        /// <summary>
        /// Gets or sets the notes (rich text).
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// A staff member with the ids of every role (the answer of GetStaff).
    /// </summary>
    public class StaffDetailResult
    {
        /// <summary>
        /// Gets or sets the staff member.
        /// </summary>
        public StaffResult Staff { get; set; } = new();

        /// <summary>
        /// Gets or sets the ids of every role of the staff member.
        /// </summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// A parish in a form select: id, name and city.
    /// </summary>
    public class StaffParishOptionResult: LookupResult
    {
        /// <summary>
        /// Gets or sets the city of the parish.
        /// </summary>
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// A mission parish in a form select: the parish it belongs to, its name and city.
    /// </summary>
    public class StaffMissionParishOptionResult: StaffParishOptionResult
    {
        /// <summary>
        /// Gets or sets the parish the mission parish belongs to.
        /// </summary>
        public int ParishId { get; set; }
    }

    /// <summary>
    /// The staff code setting of the diocese (Diocese.DioceseSetting): whether codes are generated and with which prefix.
    /// </summary>
    public class StaffCodeSettingResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the diocese generates the staff codes (the code field is then not asked for).
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the prefix of a generated code, or null.
        /// </summary>
        public string? Prefix { get; set; }
    }

    /// <summary>
    /// The lists of the Add and Edit Staff form (Diocese.usp_Staff_Manage ActionId 6).
    /// </summary>
    public class StaffOptionsResult
    {
        /// <summary>
        /// Gets or sets the roles the diocese may give staff (the Staff role and the roles the diocese added).
        /// </summary>
        public List<LookupResult> Roles { get; set; } = [];

        /// <summary>
        /// Gets or sets the prefixes.
        /// </summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>
        /// Gets or sets the blood groups.
        /// </summary>
        public List<LookupResult> BloodGroups { get; set; } = [];

        /// <summary>
        /// Gets or sets the parishes of the diocese.
        /// </summary>
        public List<StaffParishOptionResult> Parishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the mission parishes of the diocese, each with its parish.
        /// </summary>
        public List<StaffMissionParishOptionResult> MissionParishes { get; set; } = [];

        /// <summary>
        /// Gets or sets the countries.
        /// </summary>
        public List<LookupResult> Countries { get; set; } = [];

        /// <summary>
        /// Gets or sets the states, each with its country.
        /// </summary>
        public List<StateLookupResult> States { get; set; } = [];

        /// <summary>
        /// Gets or sets the staff code setting of the diocese.
        /// </summary>
        public StaffCodeSettingResult CodeSetting { get; set; } = new();
    }

    /// <summary>
    /// The answer of setting or clearing the photo (Diocese.usp_Staff_Manage ActionIds 7 and 8): the outcome and the file the service removes after a replacement.
    /// </summary>
    public class StaffFileOutcomeResult
    {
        /// <summary>
        /// Gets or sets the outcome: 1 done, 0 the staff member was not found.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the file name that was replaced or removed, or null when there was none.
        /// </summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The stored photo name of a staff member (Diocese.usp_Staff_Manage ActionId 9), for the image answer.
    /// </summary>
    public class StaffFileNameResult
    {
        /// <summary>
        /// Gets or sets the stored photo file name, or null.
        /// </summary>
        public string? PhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Diocese.usp_Staff_Manage for an add, update or delete.
    /// </summary>
    public enum StaffSaveStatus
    {
        /// <summary>The login e-mail is used by a live account.</summary>
        LoginEmailExists = -99,

        /// <summary>The code is already used in the diocese.</summary>
        CodeExists = -98,

        /// <summary>The contact e-mail is used by a live person of the diocese.</summary>
        ContactEmailExists = -97,

        /// <summary>A password is required (an add).</summary>
        PasswordNeeded = -11,

        /// <summary>No login e-mail was sent.</summary>
        LoginMissing = -10,

        /// <summary>The state does not belong to the country.</summary>
        StateCountryMismatch = -7,

        /// <summary>A role is not offered to staff, or the list is empty, or the primary role is not in it.</summary>
        RoleInvalid = -6,

        /// <summary>The parish or the mission parish is not valid.</summary>
        ParishInvalid = -5,

        /// <summary>The code is required (the diocese types its codes).</summary>
        CodeRequired = -3,

        /// <summary>The caller tried to lock, disable or delete their own account.</summary>
        OwnAccount = -2,

        /// <summary>The staff member was not found in the diocese.</summary>
        NotFound = 0,

        /// <summary>The action was done.</summary>
        Done = 1
    }
}
