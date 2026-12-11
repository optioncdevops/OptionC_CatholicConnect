namespace CatholicConnect.Institution.Infrastructure.Models.Input.StaffImport
{
    /// <summary>
    /// The upload of the Import Staff check and confirm (decision IN28): the workbook built from the template. Checked by StaffImportDTOValidator.
    /// </summary>
    public class StaffImportDTO
    {
        /// <summary>Gets or sets the Excel workbook (.xlsx).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// One row of the import as Institution.usp_StaffImport_Manage reads it from the @Rows JSON array (property names are the JSON keys; the date as yyyy-MM-dd).
    /// </summary>
    public class StaffImportRowDTO
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the phone, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the job role name, matched against the institution's active roles.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day in the role (yyyy-MM-dd).</summary>
        public string DateFrom { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person gets a login after the confirm.</summary>
        public bool CanSignIn { get; set; }
    }
}
