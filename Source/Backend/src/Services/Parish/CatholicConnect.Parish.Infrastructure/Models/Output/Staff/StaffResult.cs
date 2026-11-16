namespace CatholicConnect.Parish.Infrastructure.Models.Output.Staff
{
    /// <summary>
    /// The columns every staff answer carries: the identifier, the code and the names. The narrowest base of the staff results.
    /// </summary>
    public class StaffNameResult
    {
        /// <summary>Gets or sets the staff identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the staff code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }
    }

    /// <summary>
    /// One row of the staff grid (Parish.usp_Staff_Manage ActionId 5).
    /// </summary>
    public class StaffBaseResult: StaffNameResult
    {
        /// <summary>Gets or sets the contact e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the sign-in e-mail.</summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the primary role.</summary>
        public string PrimaryRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the staff member was added (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked out.</summary>
        public bool IsLocked { get; set; }
    }

    /// <summary>
    /// One row of the archived staff grid of Archive Users (Parish.usp_Staff_Manage ActionId 9).
    /// </summary>
    public class ArchivedStaffResult: StaffNameResult
    {
        /// <summary>Gets or sets the name of the primary role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the staff member was archived (UTC).</summary>
        public DateTime? ArchivedAt { get; set; }
    }

    /// <summary>
    /// One staff member for the edit form (Parish.usp_Staff_Manage ActionId 4, first result set): every column with the names of the lookups; never the
    /// password or a file path.
    /// </summary>
    public class StaffResult: StaffNameResult
    {
        /// <summary>Gets or sets the name prefix.</summary>
        public int? PrefixId { get; set; }

        /// <summary>Gets or sets the prefix name.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the gender: 0 male, 1 female.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the blood group.</summary>
        public int BloodGroupId { get; set; }

        /// <summary>Gets or sets the blood group name.</summary>
        public string BloodGroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mission parish.</summary>
        public int? MissionParishId { get; set; }

        /// <summary>Gets or sets the mission parish name.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets the primary role.</summary>
        public int PrimaryRoleId { get; set; }

        /// <summary>Gets or sets the name of the primary role.</summary>
        public string PrimaryRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mailing address line 1.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the mailing address line 2.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing state name.</summary>
        public string? MailingStateName { get; set; }

        /// <summary>Gets or sets the mailing country.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the mailing country name.</summary>
        public string? MailingCountryName { get; set; }

        /// <summary>Gets or sets the mailing zip code.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets a value indicating whether the physical address is the mailing address.</summary>
        public bool IsPhysicalSameAsMailing { get; set; }

        /// <summary>Gets or sets the physical address line 1.</summary>
        public string? PhysicalAddressLine1 { get; set; }

        /// <summary>Gets or sets the physical address line 2.</summary>
        public string? PhysicalAddressLine2 { get; set; }

        /// <summary>Gets or sets the physical city.</summary>
        public string? PhysicalCity { get; set; }

        /// <summary>Gets or sets the physical state.</summary>
        public int? PhysicalStateId { get; set; }

        /// <summary>Gets or sets the physical state name.</summary>
        public string? PhysicalStateName { get; set; }

        /// <summary>Gets or sets the physical country.</summary>
        public int? PhysicalCountryId { get; set; }

        /// <summary>Gets or sets the physical country name.</summary>
        public string? PhysicalCountryName { get; set; }

        /// <summary>Gets or sets the physical zip code.</summary>
        public string? PhysicalZipCode { get; set; }

        /// <summary>Gets or sets the sign-in e-mail.</summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked out.</summary>
        public bool IsLocked { get; set; }

        /// <summary>Gets or sets a value indicating whether a photo is stored (the image itself is served by StaffController.GetStaffPhoto).</summary>
        public bool HasPhoto { get; set; }

        /// <summary>Gets or sets when the staff member was added (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The answer of StaffController.GetStaff: the staff member and every role id held.
    /// </summary>
    public class StaffDetailResult
    {
        /// <summary>Gets or sets the staff member.</summary>
        public StaffResult Staff { get; set; } = new();

        /// <summary>Gets or sets the role ids (dbo.UserRole), the primary role included.</summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// The code setting of the staff form (Parish.usp_Staff_Manage ActionId 6): with automatic codes the Id field is hidden on an add.
    /// </summary>
    public class StaffSettingResult
    {
        /// <summary>Gets or sets a value indicating whether the parish generates its codes.</summary>
        public bool IsAutoCode { get; set; } = true;

        /// <summary>Gets or sets the staff code prefix, or null.</summary>
        public string? StaffCodePrefix { get; set; }
    }

    /// <summary>
    /// The answer of StaffController.GetStaffOptions: the lists of the staff form in one call.
    /// </summary>
    public class StaffOptionsResult
    {
        /// <summary>Gets or sets the roles the signed-in user may give (decision P24).</summary>
        public List<LookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the name prefixes.</summary>
        public List<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the blood groups.</summary>
        public List<BloodGroupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the mission parishes of the parish.</summary>
        public List<LookupResult> MissionParishes { get; set; } = [];

        /// <summary>Gets or sets the countries with HasStates.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the states with their country.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the code setting.</summary>
        public StaffSettingResult Setting { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of the add, update, delete, archive and restore actions of Parish.usp_Staff_Manage: the result and the photo file the service removes.
    /// </summary>
    public class StaffSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update, delete, archive or restore, or a StaffSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the photo that was replaced or removed, or null.</summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Staff_Manage (an add returns the new id when positive). The address codes are those of Parish.usp_Profile_Manage.
    /// </summary>
    public enum StaffSaveStatus
    {
        /// <summary>The staff code is used by another staff member of the parish.</summary>
        CodeExists = -99,

        /// <summary>The sign-in e-mail is used by another account.</summary>
        LoginEmailExists = -98,

        /// <summary>The mission parish is not one of the parish.</summary>
        MissionParishInvalid = -12,

        /// <summary>A new staff member needs a password.</summary>
        PasswordRequired = -11,

        /// <summary>An Admin account is changed by a caller who is not Admin.</summary>
        AdminProtected = -10,

        /// <summary>The parish types its ids and the staff member has none.</summary>
        CodeRequired = -9,

        /// <summary>The physical country has states and none was chosen.</summary>
        PhysicalStateRequired = -8,

        /// <summary>The physical state does not belong to the physical country.</summary>
        PhysicalStateNotInCountry = -7,

        /// <summary>The physical country is unknown.</summary>
        PhysicalCountryInvalid = -6,

        /// <summary>The mailing country has states and none was chosen.</summary>
        MailingStateRequired = -5,

        /// <summary>The mailing state does not belong to the mailing country.</summary>
        MailingStateNotInCountry = -4,

        /// <summary>The mailing country is unknown.</summary>
        MailingCountryInvalid = -3,

        /// <summary>The caller's own account: its roles or status cannot change, and it cannot be deleted or archived.</summary>
        OwnAccount = -2,

        /// <summary>A role is not one the caller may give.</summary>
        RoleNotAllowed = -1,

        /// <summary>The staff member does not exist in the parish (or is not archived, for a restore), or the parish is gone.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
