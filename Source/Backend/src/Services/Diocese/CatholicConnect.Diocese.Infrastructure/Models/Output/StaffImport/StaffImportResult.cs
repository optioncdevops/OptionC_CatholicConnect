namespace CatholicConnect.Diocese.Infrastructure.Models.Output.StaffImport
{
    /// <summary>
    /// One failed check of Diocese.usp_StaffImport_Manage: the worksheet row (0 when a parallel writer made the whole commit fail) and the error code.
    /// </summary>
    public class StaffImportCheckResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the error code (see <see cref="StaffImportErrorCode"/>).
        /// </summary>
        public int ErrorCode { get; set; }
    }

    /// <summary>
    /// The outcome of a commit: the rows that could not be saved (nothing is saved then) and the number of rows saved.
    /// </summary>
    public class StaffImportOutcomeResult
    {
        /// <summary>
        /// Gets or sets the failed checks.
        /// </summary>
        public List<StaffImportCheckResult> Errors { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of rows saved.
        /// </summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// The error codes of Diocese.usp_StaffImport_Manage.
    /// </summary>
    public enum StaffImportErrorCode
    {
        /// <summary>The login e-mail is used by a live account (or by two rows).</summary>
        LoginEmailExists = -99,

        /// <summary>The code is used by a live staff member of the diocese (or by two rows).</summary>
        CodeExists = -98,

        /// <summary>The contact e-mail is used by a live person of the diocese (or by two rows).</summary>
        ContactEmailExists = -97,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -7,

        /// <summary>The role is not offered to staff.</summary>
        RoleInvalid = -6,

        /// <summary>The parish or the mission parish is not valid.</summary>
        ParishInvalid = -5
    }

    /// <summary>
    /// One error of the validation answer: the worksheet row, the column heading and the message.
    /// </summary>
    public class StaffImportErrorResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number (0 for a note that belongs to no row).
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the column name.
        /// </summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the validation answer: the row number, the code and the name of the person, and whether the row can be saved.
    /// </summary>
    public class StaffImportRowResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the staff code of the file, or null.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the full name (first name and last name).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the row has no error.
        /// </summary>
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// The validation answer: the three counts, every row and the errors (at most 200).
    /// </summary>
    public class StaffImportValidationResult
    {
        /// <summary>
        /// Gets or sets the number of data rows.
        /// </summary>
        public int TotalRows { get; set; }

        /// <summary>
        /// Gets or sets the number of rows without error.
        /// </summary>
        public int ValidRows { get; set; }

        /// <summary>
        /// Gets or sets the number of rows with at least one error.
        /// </summary>
        public int ErrorRows { get; set; }

        /// <summary>
        /// Gets or sets every row.
        /// </summary>
        public List<StaffImportRowResult> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the errors.
        /// </summary>
        public List<StaffImportErrorResult> Errors { get; set; } = [];
    }

    /// <summary>
    /// The answer of a successful commit: the number of staff members saved.
    /// </summary>
    public class StaffImportCommitResult
    {
        /// <summary>
        /// Gets or sets the number of rows saved.
        /// </summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// What reading a workbook gave: a refusal of the file itself (a status code and message), or the rows and their validation.
    /// </summary>
    public class StaffImportAnalysis
    {
        /// <summary>
        /// Gets or sets the status code when the file itself is refused, 0 when it could be read.
        /// </summary>
        public long FileStatusCode { get; set; }

        /// <summary>
        /// Gets or sets the message that goes with FileStatusCode.
        /// </summary>
        public string FileStatusMessage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets every data row read.
        /// </summary>
        public List<StaffImportRowDTO> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the validation of the rows.
        /// </summary>
        public StaffImportValidationResult Validation { get; set; } = new();
    }
}
