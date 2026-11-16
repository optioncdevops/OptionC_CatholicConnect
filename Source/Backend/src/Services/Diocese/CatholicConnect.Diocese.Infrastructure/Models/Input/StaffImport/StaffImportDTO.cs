namespace CatholicConnect.Diocese.Infrastructure.Models.Input.StaffImport
{
    /// <summary>
    /// Input DTO of the Import Staff upload and validation calls: the one Excel workbook (.xlsx, at most 2 MB). Bound from the multipart form of StaffImportController.ValidateStaffImport (field name
    /// File). The diocese and the user are never part of the request.
    /// </summary>
    public class StaffImportDTO
    {
        /// <summary>
        /// Gets or sets the uploaded workbook.
        /// </summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of the Import Staff commit: the workbook of <see cref="StaffImportDTO"/> plus the one default password every imported account gets. The workbook has no password column (the legacy
    /// file did and showed the passwords in clear text); the administrator chooses this password on the Save step. It is encrypted in SQL Server, never returned and never logged.
    /// </summary>
    public class StaffImportCommitDTO: StaffImportDTO
    {
        /// <summary>
        /// Gets or sets the default password of the imported accounts.
        /// </summary>
        public string? DefaultPassword { get; set; }

        /// <summary>
        /// Gets or sets the default password typed a second time; it must equal DefaultPassword.
        /// </summary>
        public string? ConfirmPassword { get; set; }
    }

    /// <summary>
    /// One data row of the workbook after it was read: the values the repository passes to Diocese.usp_StaffImport_Manage as JSON. The property names are the JSON names the procedure reads.
    /// </summary>
    public class StaffImportRowDTO
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the first data row is 2), used to report errors.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the staff code typed in the file, or null when empty; ignored by the procedure when the diocese generates its codes.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender (0 male, 1 female).
        /// </summary>
        public byte Gender { get; set; }

        /// <summary>
        /// Gets or sets the mobile number in the format (999) 999-9999.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2, or null when empty.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail (the user name) of the account.
        /// </summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the account (the staff role or a role of the diocese); it is the primary and only role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the birth date, or null when empty.
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail, or null when empty.
        /// </summary>
        public string? ContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the blood group (dbo.BloodGroup.Id), or null.
        /// </summary>
        public int? BloodGroupId { get; set; }

        /// <summary>
        /// Gets or sets the parish the staff member works at, or null.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets the mission parish, or null.
        /// </summary>
        public int? MissionParishId { get; set; }
    }
}
