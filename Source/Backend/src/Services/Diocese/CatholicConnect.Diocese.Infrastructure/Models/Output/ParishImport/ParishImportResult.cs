namespace CatholicConnect.Diocese.Infrastructure.Models.Output.ParishImport
{
    /// <summary>
    /// One row of the check of Diocese.usp_ParishImport_Manage: a data row that cannot be saved and why (the error codes of <see cref="ParishImportErrorCode"/>).
    /// </summary>
    public class ParishImportCheckResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number, or 0 when the failure is not tied to one row (two writers raced for the same id).
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the error code.
        /// </summary>
        public int ErrorCode { get; set; }
    }

    /// <summary>
    /// The answer of the commit action: the rows that could not be saved (when there are any nothing was saved) and the number of rows saved.
    /// </summary>
    public class ParishImportOutcomeResult
    {
        /// <summary>
        /// Gets or sets the rows that could not be saved.
        /// </summary>
        public List<ParishImportCheckResult> Errors { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of parishes saved.
        /// </summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// The codes of <see cref="ParishImportCheckResult.ErrorCode"/>.
    /// </summary>
    public enum ParishImportErrorCode
    {
        /// <summary>The id is used by a parish or mission parish of the diocese (also a race on an id).</summary>
        CodeExists = -99,

        /// <summary>The e-mail is used by a parish or mission parish.</summary>
        EmailExists = -97,

        /// <summary>The administrator's login e-mail is used by an account.</summary>
        AdminEmailExists = -96,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>The vicariate is not one of the diocese.</summary>
        VicariateInvalid = -5,

        /// <summary>The pastor is not an active pastor of the diocese without a parish.</summary>
        PastorInvalid = -2
    }

    /// <summary>
    /// One error of a validation: the worksheet row, the column heading and the message to show unchanged. A row number of 0 is a closing note (more errors than are listed).
    /// </summary>
    public class ParishImportErrorResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number, or 0 for a note.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the column the error is in, or an empty text for a note.
        /// </summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// One data row as the validation answer lists it (the password is never part of it).
    /// </summary>
    public class ParishImportRowResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the parish id typed in the file, or null.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the trimmed parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the row has no error.
        /// </summary>
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// The answer of a validation: the counts, every data row and the errors (at most 200).
    /// </summary>
    public class ParishImportValidationResult
    {
        /// <summary>
        /// Gets or sets the number of data rows (blank rows are not counted).
        /// </summary>
        public int TotalRows { get; set; }

        /// <summary>
        /// Gets or sets the number of rows without an error.
        /// </summary>
        public int ValidRows { get; set; }

        /// <summary>
        /// Gets or sets the number of rows with at least one error.
        /// </summary>
        public int ErrorRows { get; set; }

        /// <summary>
        /// Gets or sets the data rows in worksheet order.
        /// </summary>
        public List<ParishImportRowResult> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the errors ordered by row, then by column.
        /// </summary>
        public List<ParishImportErrorResult> Errors { get; set; } = [];
    }

    /// <summary>
    /// The answer of a successful commit.
    /// </summary>
    public class ParishImportCommitResult
    {
        /// <summary>
        /// Gets or sets the number of parishes saved.
        /// </summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// The result of reading and checking a workbook, before it is turned into an answer: either a refusal of the file itself or the rows and their validation.
    /// </summary>
    public class ParishImportAnalysis
    {
        /// <summary>
        /// Gets or sets the status code when the file itself is refused (400 or 422), or 0 when it was read.
        /// </summary>
        public long FileStatusCode { get; set; }

        /// <summary>
        /// Gets or sets the message of the refusal of the file.
        /// </summary>
        public string FileStatusMessage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the data rows read from the workbook.
        /// </summary>
        public List<ParishImportRowDTO> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the validation of the rows.
        /// </summary>
        public ParishImportValidationResult Validation { get; set; } = new();
    }
}
