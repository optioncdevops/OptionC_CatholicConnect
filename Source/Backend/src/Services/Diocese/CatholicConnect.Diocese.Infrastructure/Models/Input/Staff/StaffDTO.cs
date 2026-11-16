namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Staff
{
    /// <summary>
    /// The columns every staff save sends (add and update): the account, the roles, the profile, the addresses and the sign-in settings. The diocese, the caller and the audit columns are never
    /// part of a body; the code and the photo are not here either (the code is chosen once, the photo travels by its own call).
    /// </summary>
    public class StaffBaseDTO
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender (0 Male, 1 Female).
        /// </summary>
        public Gender? Gender { get; set; }

        /// <summary>
        /// Gets or sets the prefix (dbo.Prefix.Id), or null.
        /// </summary>
        public int? PrefixId { get; set; }

        /// <summary>
        /// Gets or sets the middle name, or null.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the birth date, or null.
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Gets or sets the blood group (dbo.BloodGroup.Id).
        /// </summary>
        public int? BloodGroupId { get; set; }

        /// <summary>
        /// Gets or sets the parish the staff member works at (informational), or null.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the mission parish (it must belong to the parish when one is chosen), or null.
        /// </summary>
        public int? MissionParishId { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail (the legacy MemberEmail), or null.
        /// </summary>
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the mobile number in the format (999) 999-9999.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id).
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int? CountryId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mailing address is the physical address (the mailing fields are then ignored).
        /// </summary>
        public bool MailingSameAsAddress { get; set; } = true;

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
        /// Gets or sets the mailing state.
        /// </summary>
        public int? MailingStateId { get; set; }

        /// <summary>
        /// Gets or sets the mailing zip code.
        /// </summary>
        public string? MailingZipCode { get; set; }

        /// <summary>
        /// Gets or sets the mailing country.
        /// </summary>
        public int? MailingCountryId { get; set; }

        /// <summary>
        /// Gets or sets the notes (rich text), or null.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail (the user name of the staff member).
        /// </summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password: required on an add, optional on an update (empty keeps the current one). Only an encrypted copy is stored; it is never returned.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets the password typed a second time; it must equal Password.
        /// </summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is locked out.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active (false = disabled).
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the primary role (it must be one of RoleIds).
        /// </summary>
        public int PrimaryRoleId { get; set; }

        /// <summary>
        /// Gets or sets every role of the staff member (the Staff role and the roles the diocese added).
        /// </summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a staff member: the base columns plus the code (required only when the diocese does not generate codes).
    /// </summary>
    public class StaffDTO: StaffBaseDTO
    {
        /// <summary>
        /// Gets or sets the staff code (Id on the form); ignored when the diocese generates codes.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a staff member: the base columns plus the identifier. The code never changes.
    /// </summary>
    public class StaffUpdateDTO: StaffBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier (the account id) of the staff member to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the staff list: paging, search (prefix of the first name, last name, code or login e-mail) and sort (code, firstName, lastName, mobile, email, isActive).
    /// </summary>
    public class StaffQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of the staff photo upload: the staff member and the image (PNG or JPEG, at most 1 MB). Bound from a multipart form.
    /// </summary>
    public class StaffPhotoDTO: DioceseImageDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the staff member the photo belongs to.
        /// </summary>
        public int Id { get; set; }
    }
}
