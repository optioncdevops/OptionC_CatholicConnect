namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The columns every staff answer shows: the identity, the roles and the dates.
    /// </summary>
    public class StaffBaseResult
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the e-mail of the account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person holds the Admin role.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Formator role.</summary>
        public bool IsFormator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Faculty role.</summary>
        public bool IsFaculty { get; set; }

        /// <summary>Gets or sets the role numbers of the person, comma separated ("1,3"); the roles are defined in Seminary.usp_Staff_Manage (script 647).</summary>
        public string RoleIds { get; set; } = string.Empty;

        /// <summary>Gets or sets the role names of the person, comma separated ("Admin, Faculty").</summary>
        public string RoleNames { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the Admin holds the Administration group.</summary>
        public bool HasAdministration { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Formation Decisions group.</summary>
        public bool HasFormationDecisions { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the Administrator (full permissions, cannot be ended).</summary>
        public bool IsAdministrator { get; set; }

        /// <summary>Gets or sets the first day of access.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day of access, or null.</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// One row of the staff list.
    /// </summary>
    public class StaffListResult: StaffBaseResult
    {
        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 Active, 2 Ended, 3 Future.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account of the person is active (the switch of the list).</summary>
        public bool AccountIsActive { get; set; }
    }

    /// <summary>
    /// One staff member with every field of the Edit Staff form.
    /// </summary>
    public class StaffResult: StaffBaseResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff row is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the prefix, or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the gender (0 Male, 1 Female), or null.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the address.</summary>
        public bool MailingSameAsAddress { get; set; }

        /// <summary>Gets or sets the first mailing address line, or null.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the second mailing address line, or null.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city, or null.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state, or null.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing zip code, or null.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country, or null.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the notes about the staff member in this seminary, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account is active.</summary>
        public bool AccountIsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account is locked.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the person has a photo (the file name is never returned).</summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// An option of a staff list: identifier and name (a prefix or a country).
    /// </summary>
    public class StaffOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// An active state with the country it belongs to.
    /// </summary>
    public class StaffStateOptionResult: StaffOptionResult
    {
        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// The lists of the Add Staff and Edit Staff form (script 648): the roles, the prefixes, the countries and the states.
    /// </summary>
    public class StaffOptionsResult
    {
        /// <summary>Gets or sets the roles, as Seminary.usp_Staff_Manage defines them.</summary>
        public List<StaffRoleResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the active prefixes.</summary>
        public List<StaffOptionResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public List<StaffOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states, each with its country.</summary>
        public List<StaffStateOptionResult> States { get; set; } = [];
    }

    /// <summary>
    /// What setting a staff photo answers: the result code and the file name that is replaced (the file to delete).
    /// </summary>
    public class StaffPhotoSetResult
    {
        /// <summary>Gets or sets the result: 1 saved, -6 not found.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name that the new photo replaced, or null.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// One role of the Role dropdown, as Seminary.usp_Staff_Manage defines it (script 647).
    /// </summary>
    public class StaffRoleResult
    {
        /// <summary>Gets or sets the role number stored and sent by the forms (1 Admin, 2 Formator, 3 Faculty).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the role name shown to the person.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the User Rights matrix: the person and the ticked menus (comma separated, as SQL Server returns them).
    /// </summary>
    public class UserRightResult
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person holds the Admin role.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Formator role.</summary>
        public bool IsFormator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Faculty role.</summary>
        public bool IsFaculty { get; set; }

        /// <summary>Gets or sets a value indicating whether the person is the Administrator (every menu, not editable).</summary>
        public bool IsAdministrator { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets the ticked menus, comma separated ("1,3,5").</summary>
        public string FeatureIds { get; set; } = string.Empty;

        /// <summary>Gets or sets the ticked menus that are read only, comma separated.</summary>
        public string ReadOnlyFeatureIds { get; set; } = string.Empty;
    }
}
