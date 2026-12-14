namespace CatholicConnect.Parish.Infrastructure.Models.Input.DocumentForm
{
    /// <summary>
    /// One field of an online form as the form editor sends it (phase DC3): a new field has no Id; an existing field keeps its Id (its type cannot change
    /// once it has answers).
    /// </summary>
    public class DocumentFormFieldDTO
    {
        /// <summary>Gets or sets the identifier of an existing field of the form, or null for a new field.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the label (required, at most DocumentFormLimits.LabelMaxLength characters).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the field type: 1 Text, 2 Long Text, 3 Number, 4 Date, 5 Email, 6 Phone, 7 Single Choice, 8 Multiple Choice, 9 Yes/No.</summary>
        public byte FieldType { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets the options of a choice field (DocumentFormLimits.MinOptions to MaxOptions distinct texts); empty for any other type.</summary>
        public List<string> Options { get; set; } = [];

        /// <summary>Gets or sets the help text shown under the field (at most DocumentFormLimits.HelpTextMaxLength characters), or null.</summary>
        public string? HelpText { get; set; }

        /// <summary>Gets or sets the display order (0 to DocumentFormLimits.SortOrderMax).</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the field is shown to parishioners.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to save the whole form of an Online Form document (phase DC3): a field left out is deleted when it has no answer, else deactivated. Bound
    /// from the JSON body of DocumentFormController.SaveDocumentForm.
    /// </summary>
    public class DocumentFormDTO
    {
        /// <summary>Gets or sets the Online Form document of the parish.</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the fields (at most DocumentFormLimits.MaxFieldRows rows, at most DocumentFormLimits.MaxFields active).</summary>
        public List<DocumentFormFieldDTO> Fields { get; set; } = [];
    }

    /// <summary>
    /// Query of the submissions of one online form (phase DC3): the shared paging, search (the user's first or last name, the family name or code contains
    /// the text) and sort (submittedAt, the default, userName, familyName or status), the form and an optional status. Bound from the query string of
    /// DocumentFormController.GetFormSubmissions and DocumentFormController.ExportFormSubmissions.
    /// </summary>
    public class DocumentFormSubmissionQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the online form (required).</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the status filter: 1 New, 2 Reviewed, or null for both.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Input DTO to mark one submission Reviewed (phase DC3). Bound from the JSON body of DocumentFormController.ReviewFormSubmission.
    /// </summary>
    public class DocumentFormReviewDTO
    {
        /// <summary>Gets or sets the submission.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// One answer row passed to Parish.usp_DocumentCenter_Manage ActionId 9 (Parish.DocumentFormAnswerType): the field and the stored text (a Multiple
    /// Choice answer is a JSON array). Built by the service after the field rules passed.
    /// </summary>
    public class DocumentFormAnswerRowDTO
    {
        /// <summary>Gets or sets the field.</summary>
        public int FieldId { get; set; }

        /// <summary>Gets or sets the stored answer (at most DocumentFormLimits.AnswerMaxLength characters).</summary>
        public string Value { get; set; } = string.Empty;
    }
}
