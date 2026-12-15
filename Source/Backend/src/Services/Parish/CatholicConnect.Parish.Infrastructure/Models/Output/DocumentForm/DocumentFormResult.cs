namespace CatholicConnect.Parish.Infrastructure.Models.Output.DocumentForm
{
    /// <summary>
    /// The columns of an online form field the parishioner's form and the staff editor share (phase DC3).
    /// </summary>
    public class DocumentFormFieldBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type: 1 Text, 2 Long Text, 3 Number, 4 Date, 5 Email, 6 Phone, 7 Single Choice, 8 Multiple Choice, 9 Yes/No.</summary>
        public byte FieldType { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets the options as stored (a JSON array of texts), or null; read by the service only, never sent to the browser.</summary>
        [JsonIgnore]
        public string? OptionsJson { get; set; }

        /// <summary>Gets or sets the options of a choice field (empty for any other type); filled by the service from OptionsJson.</summary>
        public List<string> Options { get; set; } = [];

        /// <summary>Gets or sets the help text, or null.</summary>
        public string? HelpText { get; set; }
    }

    /// <summary>
    /// One field of an online form in the staff editor (Parish.usp_DocumentForm_Manage ActionId 3, second result set).
    /// </summary>
    public class DocumentFormFieldResult: DocumentFormFieldBaseResult
    {
        /// <summary>Gets or sets the display order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the field is shown to parishioners.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the field has answers (its type can no longer change and it is deactivated, not deleted, when left out).</summary>
        public bool HasAnswers { get; set; }
    }

    /// <summary>
    /// The columns of an online form the staff editor and the Documents Center share.
    /// </summary>
    public class DocumentFormBaseResult
    {
        /// <summary>Gets or sets the document.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// One online form with every field for the staff editor (Parish.usp_DocumentForm_Manage ActionId 3).
    /// </summary>
    public class DocumentFormResult: DocumentFormBaseResult
    {
        /// <summary>Gets or sets the status: 1 Draft, 2 Published.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the fields, active and inactive, by display order.</summary>
        public List<DocumentFormFieldResult> Fields { get; set; } = [];
    }

    /// <summary>
    /// One online form to fill in, in the Documents Center (Parish.usp_DocumentCenter_Manage ActionId 8).
    /// </summary>
    public class CenterFormResult: DocumentFormBaseResult
    {
        /// <summary>Gets or sets the description, or null when hidden or empty.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the active fields, by display order.</summary>
        public List<DocumentFormFieldBaseResult> Fields { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a form submission (Parish.usp_DocumentCenter_Manage ActionId 9).
    /// </summary>
    public class CenterFormSubmitResult
    {
        /// <summary>Gets or sets the outcome: 1 done, or a DocumentFormStatus refusal.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the new submission, or 0.</summary>
        public int SubmissionId { get; set; }

        /// <summary>Gets or sets the number of staff notified.</summary>
        public int NotifiedCount { get; set; }
    }

    /// <summary>
    /// One row of My Form Submissions (Parish.usp_DocumentCenter_Manage ActionId 10).
    /// </summary>
    public class MyFormSubmissionResult
    {
        /// <summary>Gets or sets the submission.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the form.</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the form title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets when the form was submitted (UTC).</summary>
        public DateTime SubmittedAt { get; set; }

        /// <summary>Gets or sets the status: 1 New, 2 Reviewed.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One row of the submissions of a form (Parish.usp_DocumentForm_Manage ActionId 5, and the rows of the export, ActionId 6).
    /// </summary>
    public class DocumentFormSubmissionListResult
    {
        /// <summary>Gets or sets the submission.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the user who submitted the form (0 in the export rows).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the user's name.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the user's family at the time, or null.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the code of the user's family at the time, or null.</summary>
        public string? FamilyCode { get; set; }

        /// <summary>Gets or sets when the form was submitted (UTC).</summary>
        public DateTime SubmittedAt { get; set; }

        /// <summary>Gets or sets the status: 1 New, 2 Reviewed.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// One submission with its answers (Parish.usp_DocumentForm_Manage ActionId 4).
    /// </summary>
    public class DocumentFormSubmissionResult: DocumentFormSubmissionListResult
    {
        /// <summary>Gets or sets the form.</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the form title.</summary>
        public string DocumentTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets who marked it reviewed, or null.</summary>
        public string? ReviewedByName { get; set; }

        /// <summary>Gets or sets when it was marked reviewed (UTC), or null.</summary>
        public DateTime? ReviewedAt { get; set; }

        /// <summary>Gets or sets the answers of every active or answered field, by display order.</summary>
        public List<DocumentFormAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// One answer of a submission (Parish.usp_DocumentForm_Manage ActionId 4, second result set).
    /// </summary>
    public class DocumentFormAnswerResult
    {
        /// <summary>Gets or sets the field.</summary>
        public int FieldId { get; set; }

        /// <summary>Gets or sets the field label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type.</summary>
        public byte FieldType { get; set; }

        /// <summary>Gets or sets the answer as stored (a Multiple Choice answer is read as a JSON array of the options and sent as the joined text of the
        /// options, DocumentFormLimits.ExportOptionSeparator), or null when not answered.</summary>
        public string? Value { get; set; }
    }

    /// <summary>
    /// One column of the export: a field that is active or has answers (Parish.usp_DocumentForm_Manage ActionId 6, second result set).
    /// </summary>
    public class DocumentFormColumnResult
    {
        /// <summary>Gets or sets the field.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the label (the column header).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type.</summary>
        public byte FieldType { get; set; }
    }

    /// <summary>
    /// One answer cell of the export (Parish.usp_DocumentForm_Manage ActionId 6, fifth result set).
    /// </summary>
    public class DocumentFormAnswerCellResult
    {
        /// <summary>Gets or sets the submission.</summary>
        public int SubmissionId { get; set; }

        /// <summary>Gets or sets the field.</summary>
        public int FieldId { get; set; }

        /// <summary>Gets or sets the stored answer.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>
    /// The rows of the Excel export of the submissions of a form (Parish.usp_DocumentForm_Manage ActionId 6).
    /// </summary>
    public class DocumentFormExportResult: DocumentFormBaseResult
    {
        /// <summary>Gets or sets the field columns, by display order.</summary>
        public List<DocumentFormColumnResult> Columns { get; set; } = [];

        /// <summary>Gets or sets the submissions of the page.</summary>
        public List<DocumentFormSubmissionListResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the number of submissions that match the filters.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the answers of the page's submissions.</summary>
        public List<DocumentFormAnswerCellResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// The field map of one file and the signed-in user's own data for a personalised PDF (Parish.usp_DocumentCenter_Manage ActionId 11).
    /// </summary>
    public class DocumentPersonalisationResult
    {
        /// <summary>Gets or sets the field map of the file (FieldName, DataKey; DocumentFileId is not read).</summary>
        public List<DocumentFieldMapResult> FieldMap { get; set; } = [];

        /// <summary>Gets or sets the user's data, or null when the user has no member in the parish (the blank form is served).</summary>
        public DocumentPersonalDataResult? Data { get; set; }
    }

    /// <summary>
    /// The signed-in user's own member, family and parish data a personalised PDF is filled with (Parish.usp_DocumentCenter_Manage ActionId 11, second
    /// result set); never sent to the browser as such.
    /// </summary>
    public class DocumentPersonalDataResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender: 0 Male, 1 Female, or null.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string? FamilyName { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string? FamilyCode { get; set; }

        /// <summary>Gets or sets the address lines.</summary>
        public string? AddressLine { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string? ParishName { get; set; }
    }

    /// <summary>
    /// The outcomes of Parish.usp_DocumentForm_Manage (ActionIds 1 and 2) and of the submission (Parish.usp_DocumentCenter_Manage ActionId 9).
    /// </summary>
    public enum DocumentFormStatus
    {
        /// <summary>A published form would be left without an active field.</summary>
        NoActiveField = -11,

        /// <summary>A required active field has no answer.</summary>
        RequiredMissing = -5,

        /// <summary>More than DocumentFormLimits.MaxFields active fields.</summary>
        TooManyFields = -4,

        /// <summary>The type of a field that has answers cannot change.</summary>
        TypeLocked = -3,

        /// <summary>A field that is not a field (or an active field) of the form.</summary>
        FieldInvalid = -2,

        /// <summary>No such online form, submission or visible form.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
