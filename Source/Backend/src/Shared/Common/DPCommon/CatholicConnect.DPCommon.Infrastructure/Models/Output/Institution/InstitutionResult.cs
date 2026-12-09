namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.Institution
{
    /// <summary>
    /// The columns every institution output shows (a row of the list and the details).
    /// </summary>
    public class InstitutionBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese the institution lies in (dbo.Diocese.Id).</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese the institution lies in (the Congregation portal lists several dioceses).</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the diocese's code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the type.</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the type name.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner kind (1 to 4).</summary>
        public byte SponsorKind { get; set; }

        /// <summary>Gets or sets the owner name: the diocese, the parish, the congregation, or "Independent Catholic".</summary>
        public string? OwnerName { get; set; }

        /// <summary>Gets or sets the parish the institution is located in, or null.</summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>Gets or sets the name of that parish, or null.</summary>
        public string? LocatedInParishName { get; set; }

        /// <summary>Gets or sets the date established, or null.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the date closed, or null when open.</summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the institution is open.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese owns the institution and may change it (kinds 1 and 4).</summary>
        public bool CanEdit { get; set; }

        /// <summary>Gets or sets the number of current staff rows.</summary>
        public int StaffCount { get; set; }
    }

    /// <summary>
    /// A row of the Institutions list.
    /// </summary>
    public class InstitutionListResult: InstitutionBaseResult
    {
        /// <summary>Gets or sets the name of the first current Admin, or null.</summary>
        public string? AdminName { get; set; }
    }

    /// <summary>
    /// The Institution Details page (dbo.usp_Institution_Manage action 4).
    /// </summary>
    public class InstitutionDetailResult: InstitutionBaseResult
    {
        /// <summary>Gets or sets the parish owner (kind 2), or null.</summary>
        public int? SponsorParishId { get; set; }

        /// <summary>Gets or sets the congregation presence owner (kind 3), or null.</summary>
        public int? SponsorPresenceId { get; set; }

        /// <summary>Gets or sets the recognition date of an Independent Catholic institution, or null.</summary>
        public DateTime? CatholicRecognitionOn { get; set; }

        /// <summary>Gets or sets the reason of the closing, or null.</summary>
        public string? ClosedReason { get; set; }

        /// <summary>Gets or sets the first address line (kept by the institution portal).</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the phone.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the website.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the motto.</summary>
        public string? Motto { get; set; }

        /// <summary>Gets or sets the vision.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the stored logo file name, or null.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the number of documents.</summary>
        public int DocumentCount { get; set; }

        /// <summary>Gets or sets the number of open supporting parishes.</summary>
        public int SupportingParishCount { get; set; }
    }

    /// <summary>
    /// An identifier and a name of a select of the institution forms.
    /// </summary>
    public class InstitutionLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A parish of the diocese for the parish selects (a mission parish carries its main parish).
    /// </summary>
    public class InstitutionParishOptionResult: InstitutionLookupResult
    {
        /// <summary>Gets or sets the main parish of a mission parish, or null.</summary>
        public string? Detail { get; set; }

        /// <summary>Gets or sets the diocese of the parish (the Congregation portal lists the parishes of every diocese it is present in).</summary>
        public int DioceseId { get; set; }
    }

    /// <summary>
    /// An owner the signed-in portal may choose on the institution form: the parish or one of its mission parishes, or an active presence of the congregation (Name = the diocese).
    /// </summary>
    public class InstitutionOwnerOptionResult: InstitutionLookupResult
    {
        /// <summary>Gets or sets the diocese of the owner.</summary>
        public int DioceseId { get; set; }
    }

    /// <summary>
    /// The lists of the institution forms (dbo.usp_Institution_Manage action 6).
    /// </summary>
    public class InstitutionOptionsResult
    {
        /// <summary>Gets or sets the active institution types.</summary>
        public List<InstitutionLookupResult> Types { get; set; } = [];

        /// <summary>Gets or sets the live parishes of the diocese.</summary>
        public List<InstitutionParishOptionResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the job role categories.</summary>
        public List<InstitutionLookupResult> RoleCategories { get; set; } = [];

        /// <summary>Gets or sets the document types.</summary>
        public List<InstitutionLookupResult> DocumentTypes { get; set; } = [];

        /// <summary>Gets or sets the owners the signed-in portal may choose (empty on the Diocese portal).</summary>
        public List<InstitutionOwnerOptionResult> Owners { get; set; } = [];
    }

    /// <summary>
    /// A live institution of the diocese whose name is the same as or similar to the name typed (decision IN26).
    /// </summary>
    public class InstitutionSimilarResult: InstitutionLookupResult
    {
        /// <summary>Gets or sets the type name.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner name.</summary>
        public string? OwnerName { get; set; }

        /// <summary>Gets or sets a value indicating whether the name is exactly the same (a save is refused).</summary>
        public bool IsExact { get; set; }
    }

    /// <summary>
    /// A current Admin of an institution (the Administrators tab).
    /// </summary>
    public class InstitutionAdministratorResult
    {
        /// <summary>Gets or sets the staff row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the job role name.</summary>
        public string JobRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the person became Admin.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets a value indicating whether the staff row is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the sign-in account exists yet (phase IN2).</summary>
        public bool HasAccount { get; set; }
    }

    /// <summary>
    /// A supporting parish of an institution (the Supporting Parishes tab).
    /// </summary>
    public class InstitutionParishResult
    {
        /// <summary>Gets or sets the link identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the support started.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>Gets or sets the date the support ended, or null.</summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets a value indicating whether the support is current.</summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// A finding of dbo.usp_InstitutionImport_Manage on one row.
    /// </summary>
    public class InstitutionImportFindingResult
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the finding (InstitutionImportCode).</summary>
        public int ResultCode { get; set; }

        /// <summary>Gets or sets the severity (InstitutionImportSeverity).</summary>
        public byte Severity { get; set; }
    }

    /// <summary>
    /// The answer of the import commit procedure: the rows refused at the moment of saving and the number saved.
    /// </summary>
    public class InstitutionImportOutcomeResult
    {
        /// <summary>Gets or sets the error findings of the rows that were not saved.</summary>
        public List<InstitutionImportFindingResult> Errors { get; set; } = [];

        /// <summary>Gets or sets the number of rows saved.</summary>
        public int ImportedRows { get; set; }
    }

    /// <summary>
    /// A message on one row of the import (an error or a warning), as the import page lists it.
    /// </summary>
    public class InstitutionImportMessageResult
    {
        /// <summary>Gets or sets the worksheet row number (0 for a message about the whole list).</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the column heading the message is about, or empty.</summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>Gets or sets the message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the message is a warning (the row is saved anyway).</summary>
        public bool IsWarning { get; set; }
    }

    /// <summary>
    /// One row of the import as the check step shows it.
    /// </summary>
    public class InstitutionImportRowResult
    {
        /// <summary>Gets or sets the worksheet row number.</summary>
        public int RowNumber { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the type name.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner text.</summary>
        public string OwnedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the row can be saved.</summary>
        public bool IsValid { get; set; }

        /// <summary>Gets or sets a value indicating whether the row has a warning.</summary>
        public bool HasWarning { get; set; }
    }

    /// <summary>
    /// The check step of the import: the counts, the rows and the messages.
    /// </summary>
    public class InstitutionImportValidationResult
    {
        /// <summary>Gets or sets the number of data rows.</summary>
        public int TotalRows { get; set; }

        /// <summary>Gets or sets the number of rows that can be saved.</summary>
        public int ValidRows { get; set; }

        /// <summary>Gets or sets the number of rows with an error.</summary>
        public int ErrorRows { get; set; }

        /// <summary>Gets or sets the number of rows that can be saved but have a warning.</summary>
        public int WarningRows { get; set; }

        /// <summary>Gets or sets the rows.</summary>
        public List<InstitutionImportRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the messages, in row order.</summary>
        public List<InstitutionImportMessageResult> Messages { get; set; } = [];
    }

    /// <summary>
    /// The answer of the import confirm: the number of rows saved and skipped.
    /// </summary>
    public class InstitutionImportCommitResult
    {
        /// <summary>Gets or sets the number of rows saved.</summary>
        public int ImportedRows { get; set; }

        /// <summary>Gets or sets the number of rows skipped because of an error.</summary>
        public int SkippedRows { get; set; }
    }

    /// <summary>
    /// The analysis of an uploaded workbook, shared by the check and the confirm: a refusal of the file, or the rows sent to the procedure with the check result.
    /// </summary>
    public class InstitutionImportAnalysis
    {
        /// <summary>Gets or sets the status code of a refusal of the file, or 0 when the file was read.</summary>
        public int FileStatusCode { get; set; }

        /// <summary>Gets or sets the message of a refusal of the file.</summary>
        public string FileStatusMessage { get; set; } = string.Empty;

        /// <summary>Gets or sets the rows that passed the shape checks (sent to the procedure).</summary>
        public List<InstitutionImportRowDTO> Rows { get; set; } = [];

        /// <summary>Gets or sets the check result.</summary>
        public InstitutionImportValidationResult Validation { get; set; } = new();
    }
}
