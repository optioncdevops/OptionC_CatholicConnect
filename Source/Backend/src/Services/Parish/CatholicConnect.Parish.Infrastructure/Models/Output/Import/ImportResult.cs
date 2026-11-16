namespace CatholicConnect.Parish.Infrastructure.Models.Output.Import
{
    /// <summary>
    /// The pending upload of an import of the parish (Parish.ImportBatch): which file, when and by whom, and whether the parish types its codes. The summary of
    /// each import adds its counts.
    /// </summary>
    public class ImportBatchResult
    {
        /// <summary>Gets or sets the pending upload; 0 when the stage was refused because the parish no longer exists.</summary>
        public int BatchId { get; set; }

        /// <summary>Gets or sets the name of the uploaded file.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the file was uploaded (UTC).</summary>
        public DateTime UploadedAt { get; set; }

        /// <summary>Gets or sets the name of the user who uploaded it.</summary>
        public string UploadedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the parish generates the codes (the code columns of the sheet are then ignored).</summary>
        public bool IsAutoCode { get; set; }
    }

    /// <summary>
    /// One pending row of an import: its sheet row number, the bits of the rules it fails (0 for a row that will be imported) and their messages (filled by the
    /// service from the catalog). A password is never part of a row.
    /// </summary>
    public class ImportRowResult
    {
        /// <summary>Gets or sets the row number in the sheet.</summary>
        public int RowNo { get; set; }

        /// <summary>Gets or sets the bits of the failed rules (the ErrorFlags of script 075).</summary>
        public long ErrorFlags { get; set; }

        /// <summary>Gets or sets the message of each failed rule, in the order of the bits.</summary>
        public IReadOnlyList<string> Errors { get; set; } = [];
    }

    /// <summary>
    /// The person columns a pending staff row and a pending member row show, as typed (cut to the column).
    /// </summary>
    public class ImportPersonRowResult: ImportRowResult
    {
        /// <summary>Gets or sets the code as typed.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the prefix as typed.</summary>
        public string? Prefix { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the middle name.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the gender as typed.</summary>
        public string? Gender { get; set; }

        /// <summary>Gets or sets the date of birth as typed.</summary>
        public string? DateOfBirth { get; set; }

        /// <summary>Gets or sets the blood group as typed.</summary>
        public string? BloodGroup { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the contact e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the sign-in e-mail.</summary>
        public string? LoginEmail { get; set; }
    }

    /// <summary>
    /// The lists an import template offers as drop-downs (the names the procedure resolves) and the code setting of the parish.
    /// </summary>
    public class ImportOptionsResult
    {
        /// <summary>Gets or sets the active prefixes.</summary>
        public IReadOnlyList<LookupResult> Prefixes { get; set; } = [];

        /// <summary>Gets or sets the active blood groups.</summary>
        public IReadOnlyList<LookupResult> BloodGroups { get; set; } = [];

        /// <summary>Gets or sets the mission parishes of the parish.</summary>
        public IReadOnlyList<LookupResult> MissionParishes { get; set; } = [];

        /// <summary>Gets or sets the active countries.</summary>
        public IReadOnlyList<LookupResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states of the active countries.</summary>
        public IReadOnlyList<LookupResult> States { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the parish generates the codes.</summary>
        public bool IsAutoCode { get; set; } = true;
    }

    /// <summary>
    /// The code setting row the options of an import end with.
    /// </summary>
    public class ImportSettingResult
    {
        /// <summary>Gets or sets a value indicating whether the parish generates the codes.</summary>
        public bool IsAutoCode { get; set; } = true;
    }

    /// <summary>
    /// The outcome of a confirm: Result 1 done, 0 not the pending upload, -1 no row without an error. Each import adds its counts.
    /// </summary>
    public class ImportCommitResult
    {
        /// <summary>Gets or sets the outcome (an ImportCommitStatus).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcomes of a confirm (the Result values of action 2 of the import procedures).
    /// </summary>
    public enum ImportCommitStatus
    {
        /// <summary>The rows without an error were saved and the upload was removed.</summary>
        Done = 1,

        /// <summary>The batch is not the parish's pending upload (replaced by a newer upload, discarded or already confirmed).</summary>
        NotPending = 0,

        /// <summary>Every row has an error; nothing was saved and the upload stays.</summary>
        NothingValid = -1
    }
}
