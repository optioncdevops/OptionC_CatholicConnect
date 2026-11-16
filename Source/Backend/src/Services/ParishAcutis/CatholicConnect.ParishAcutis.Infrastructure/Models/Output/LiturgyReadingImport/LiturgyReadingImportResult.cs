namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.LiturgyReadingImport
{
    /// <summary>
    /// A row of the table-valued parameter whose date already has a reading (result of ParishAcutis.usp_LiturgyReading_Import ActionId 1, mapped by Dapper).
    /// </summary>
    public class LiturgyImportExistingDateResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the date that is taken.
        /// </summary>
        public DateOnly LiturgyDate { get; set; }
    }

    /// <summary>
    /// The outcome row of the commit (ParishAcutis.usp_LiturgyReading_Import ActionId 2): the number of readings inserted, or -1 when a date is taken (nothing was saved).
    /// </summary>
    public class LiturgyImportSaveResult
    {
        /// <summary>
        /// Gets or sets the number of readings inserted, or -1 (<see cref="LiturgyReadingSaveStatus.DateExists"/>) when a date already has a reading.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// A data row of the import file as the preview shows it.
    /// </summary>
    public class LiturgyImportRowResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the first data row is 2).
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the date of the row, or null when the cell was empty or not a date.
        /// </summary>
        public DateOnly? LiturgyDate { get; set; }

        /// <summary>
        /// Gets or sets the title of the row (empty when the cell was empty).
        /// </summary>
        public string LiturgyTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the row has no error.
        /// </summary>
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// One problem found in the import file.
    /// </summary>
    public class LiturgyImportErrorResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number; 0 for the closing note of a list that was cut.
        /// </summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the column name (Date, Title, First Reading, ...), empty for the closing note and for a problem of the whole row.
        /// </summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message, a complete Title Case sentence.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of ImportValidate and the data of a refused ImportCommit: the counts, every data row and the errors.
    /// </summary>
    public class LiturgyImportValidationResult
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
        /// Gets or sets every data row, in worksheet order.
        /// </summary>
        public List<LiturgyImportRowResult> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the errors by row (at most the first 200, with a closing note when more exist).
        /// </summary>
        public List<LiturgyImportErrorResult> Errors { get; set; } = [];
    }

    /// <summary>
    /// The answer of a successful ImportCommit.
    /// </summary>
    public class LiturgyImportCommitResult
    {
        /// <summary>
        /// Gets or sets the number of readings saved.
        /// </summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// What reading an import file produced, for the validate and commit steps to share: either a problem with the file itself, or the checked rows.
    /// </summary>
    public class LiturgyImportAnalysis
    {
        /// <summary>
        /// Gets or sets the status code of a problem with the file itself (400 or 422), or 0 when the file could be read.
        /// </summary>
        public long FileStatusCode { get; set; }

        /// <summary>
        /// Gets or sets the message of a problem with the file itself, empty when there is none.
        /// </summary>
        public string FileStatusMessage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the counts, the rows and the errors of a file that could be read.
        /// </summary>
        public LiturgyImportValidationResult Validation { get; set; } = new();

        /// <summary>
        /// Gets or sets the typed rows of a file that could be read, in worksheet order, with the dates as parsed (only a row without an error is saved).
        /// </summary>
        public List<LiturgyReadingImportRowDTO> Rows { get; set; } = [];
    }
}
