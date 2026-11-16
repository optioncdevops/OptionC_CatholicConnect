namespace CatholicConnect.Parish.Infrastructure.Models.Input.Staff
{
    /// <summary>
    /// The columns every staff save sends (add and update), as the multipart form fields of the staff form: the contact details of the base (mobile, mailing
    /// and physical address, the My Profile data), the profile, the roles, the sign-in data and the photo. The parish, the code (after an add) and the audit
    /// columns are never part of the request; which roles may be given is decided on the server (decision P24).
    /// </summary>
    public class StaffBaseDTO: ContactDTO
    {
        /// <summary>
        /// Gets or sets the name prefix (dbo.Prefix.Id), or null.
        /// </summary>
        public int? PrefixId { get; set; }

        /// <summary>
        /// Gets or sets the first name (required).
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the middle name.
        /// </summary>
        public string? MiddleName { get; set; }

        /// <summary>
        /// Gets or sets the last name (required).
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender: 0 male, 1 female (required).
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Gets or sets the date of birth (required, not in the future).
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the blood group (dbo.BloodGroup.Id, required).
        /// </summary>
        public int BloodGroupId { get; set; }

        /// <summary>
        /// Gets or sets the mission parish of the staff member (a mission parish of the parish), or null.
        /// </summary>
        public int? MissionParishId { get; set; }

        /// <summary>
        /// Gets or sets the primary role (required; one of the roles the caller may give).
        /// </summary>
        public int PrimaryRoleId { get; set; }

        /// <summary>
        /// Gets or sets every role of the staff member (the primary role is added when missing); repeated form fields.
        /// </summary>
        public List<int> RoleIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the contact e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the sign-in e-mail (required, unique among accounts).
        /// </summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sign-in password (required on an add; empty keeps the current one on an update; never returned).
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets the password typed again (must equal the password when one is typed).
        /// </summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active (the legacy "Disable Account" radio, inverted).
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the account is locked out.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets the new photo (PNG or JPEG, at most 1 MB), or null to keep the current one.
        /// </summary>
        public IFormFile? Photo { get; set; }
    }

    /// <summary>
    /// Input DTO to add a staff member: the staff columns and the code when the parish types its ids. Bound from the multipart form of StaffController.SaveStaff.
    /// </summary>
    public class StaffDTO: StaffBaseDTO
    {
        /// <summary>
        /// Gets or sets the staff code; required when the parish types its ids, ignored otherwise.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a staff member: the staff columns plus the identifier and the photo removal switch (the code never changes). Bound from the multipart
    /// form of StaffController.UpdateStaff.
    /// </summary>
    public class StaffUpdateDTO: StaffBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the staff member to update (dbo.UserDetails.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current photo is removed (ignored when a new photo is uploaded).
        /// </summary>
        public bool RemovePhoto { get; set; }
    }

    /// <summary>
    /// Query of the staff and archived staff lists: the shared paging, search (prefix of the last name, first name, code or sign-in e-mail) and sort (code, name,
    /// role, createdOn, status; archivedOn for the archived list). Bound from the query string of StaffController.GetStaffList and GetArchivedStaff.
    /// </summary>
    public class StaffQueryDTO: PagedQueryDTO
    {
    }
}
