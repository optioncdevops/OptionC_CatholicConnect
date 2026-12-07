namespace CatholicConnect.Institution.Infrastructure.Models.Output.StaffImport
{
    /// <summary>
    /// One finding of Institution.usp_StaffImport_Manage (script 668).
    /// </summary>
    public class StaffImportFindingResult
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the finding (StaffImportCode).</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the severity (1 error).</summary>
        public byte Severity { get; set; }
    }

    /// <summary>
    /// What the commit of Institution.usp_StaffImport_Manage answers: the errors of the rows not saved, the count saved and the staff rows to invite.
    /// </summary>
    public class StaffImportOutcomeResult
    {
        /// <summary>Gets or sets the findings of the rows that were not saved.</summary>
        public List<StaffImportFindingResult> Errors { get; set; } = [];

        /// <summary>Gets or sets the number of rows saved.</summary>
        public int ImportedRows { get; set; }

        /// <summary>Gets or sets the staff rows saved with Can Sign In (invited after the commit).</summary>
        public List<int> SignInStaffIds { get; set; } = [];
    }

    /// <summary>
    /// One message of the check: the row, the column and the text.
    /// </summary>
    public class StaffImportMessageResult
    {
        /// <summary>Gets or sets the worksheet row number (0 for a message about the whole list).</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the column the message is about.</summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>Gets or sets the message.</summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the check as the page lists it.
    /// </summary>
    public class StaffImportRowResult
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the name as "Last, First".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the job role name as written.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person gets a login.</summary>
        public bool CanSignIn { get; set; }

        /// <summary>Gets or sets a value indicating whether the row can be saved.</summary>
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// The check of an import file (ValidateStaffImport, and the body of a refused CommitStaffImport).
    /// </summary>
    public class StaffImportValidationResult
    {
        /// <summary>Gets or sets the number of data rows read.</summary>
        public int TotalRows { get; set; }

        /// <summary>Gets or sets the number of rows that can be saved.</summary>
        public int ValidRows { get; set; }

        /// <summary>Gets or sets the number of rows with an error.</summary>
        public int ErrorRows { get; set; }

        /// <summary>Gets or sets the rows with their check.</summary>
        public List<StaffImportRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the messages, at most StaffImportLimits.MaxListedMessages.</summary>
        public List<StaffImportMessageResult> Messages { get; set; } = [];
    }

    /// <summary>
    /// The answer of a successful CommitStaffImport.
    /// </summary>
    public class StaffImportCommitResult
    {
        /// <summary>Gets or sets the number of rows saved.</summary>
        public int ImportedRows { get; set; }

        /// <summary>Gets or sets the number of rows skipped.</summary>
        public int SkippedRows { get; set; }

        /// <summary>Gets or sets the number of Can Sign In rows that were invited or given access.</summary>
        public int InvitedRows { get; set; }
    }

    /// <summary>
    /// The analysis of a workbook shared by the check and the confirm (StaffImportService.AnalyzeImportAsync): a refusal of the file, or the usable rows and the check.
    /// </summary>
    public class StaffImportAnalysis
    {
        /// <summary>Gets or sets the status of a refused file, or 0 when the file was read.</summary>
        public int FileStatusCode { get; set; }

        /// <summary>Gets or sets the message of a refused file.</summary>
        public string FileStatusMessage { get; set; } = string.Empty;

        /// <summary>Gets or sets the rows without a shape error, as sent to the database.</summary>
        public List<StaffImportRowDTO> Rows { get; set; } = [];

        /// <summary>Gets or sets the check.</summary>
        public StaffImportValidationResult Validation { get; set; } = new();
    }
}
