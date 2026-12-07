namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Staff
{
    /// <summary>
    /// The fields of the Add and Edit Staff forms (Administration > Staff And Rights, URD 7.11): the person, the roles, the Admin permission groups, the Confidential Documents right
    /// and the dates of access.
    /// </summary>
    public class StaffBaseDTO
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the sign-in e-mail. On Add Staff an existing account with it is reused (the person works in another seminary too); on Edit Staff it replaces the e-mail of the account, which changes the sign-in in every seminary of the person.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the prefix (dbo.Prefix), or null.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the gender (0 Male, 1 Female), or null.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the contact e-mail (not the sign-in e-mail), or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (dbo.State), or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country (dbo.Country), or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the address above (the mailing fields are then ignored).</summary>
        public bool MailingSameAsAddress { get; set; } = true;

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

        /// <summary>Gets or sets a value indicating whether the sign-in account is active (a new account is active).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the sign-in account is locked.</summary>
        public bool IsLocked { get; set; }
        /// <summary>Gets or sets the role numbers of the person, from the role list of Seminary.usp_Staff_Manage (1 Admin, 2 Formator, 3 Faculty); a person may hold several.</summary>
        public List<int> RoleIds { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the Admin holds the Administration group (ignored for a person who is not Admin).</summary>
        public bool HasAdministration { get; set; }

        /// <summary>Gets or sets a value indicating whether the Admin holds the Formation Decisions group (ignored for a person who is not Admin).</summary>
        public bool HasFormationDecisions { get; set; }

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool HasConfidentialDocuments { get; set; }

        /// <summary>Gets or sets the first day of access.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day of access, or null (access ends on this date).</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// The Add Staff form: the fields, the sign-in e-mail and, for a person who has no Seminary Portal account yet, the first password the Admin types and tells the person
    /// (owner decision 2026-11-30).
    /// </summary>
    public class StaffDTO: StaffBaseDTO
    {
        /// <summary>Gets or sets the first password, or null when the account exists already.</summary>
        public string? Password { get; set; }
    }

    /// <summary>
    /// The Edit Staff form: the staff member and the fields (the e-mail is not changed here).
    /// </summary>
    public class StaffUpdateDTO: StaffBaseDTO
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The photo of a staff member (PNG or JPEG, at most 1 MB), sent as a form with the file.
    /// </summary>
    public class StaffPhotoDTO: StaffIdDTO
    {
        /// <summary>Gets or sets the uploaded image.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One staff member to act on (End Access).
    /// </summary>
    public class StaffIdDTO
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A new password for a staff member's account, typed by the Admin.
    /// </summary>
    public class StaffPasswordDTO: StaffIdDTO
    {
        /// <summary>Gets or sets the new password; encrypted in SQL Server, never logged or returned.</summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Active switch of the staff list: a staff member and whether the sign-in account is active.
    /// </summary>
    public class StaffActiveDTO: StaffIdDTO
    {
        /// <summary>Gets or sets a value indicating whether the sign-in account is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The ticks of one staff member on User Rights.
    /// </summary>
    public class UserRightRowDTO
    {
        /// <summary>Gets or sets the Seminary.Staff identifier.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the staff menus ticked (1 Dashboard to 9 Reports).</summary>
        public List<int> FeatureIds { get; set; } = [];

        /// <summary>Gets or sets the ticked menus that are read only.</summary>
        public List<int> ReadOnlyFeatureIds { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the person holds the Confidential Documents right.</summary>
        public bool Confidential { get; set; }
    }

    /// <summary>
    /// The User Rights matrix saved at once (the Administrator's row is never changed).
    /// </summary>
    public class UserRightsDTO
    {
        /// <summary>Gets or sets the rows.</summary>
        public List<UserRightRowDTO> Rows { get; set; } = [];
    }

    /// <summary>
    /// The list query of the staff: paging, search on name and e-mail, sort Name, StartDate or Status.
    /// </summary>
    public class StaffQueryDTO: PagedQueryDTO
    {
    }
}
