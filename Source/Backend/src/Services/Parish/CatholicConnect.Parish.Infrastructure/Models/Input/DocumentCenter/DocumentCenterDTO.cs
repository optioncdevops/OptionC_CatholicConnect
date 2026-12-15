namespace CatholicConnect.Parish.Infrastructure.Models.Input.DocumentCenter
{
    /// <summary>
    /// Query of the Documents Center: the shared paging, search (the title, the shown description or the keywords contain the text) and sort (relevant, the
    /// default, newest or title), and optional filters. Bound from the query string of DocumentCenterController.GetCenterDocuments. The parish is the token's.
    /// </summary>
    public class CenterDocumentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category filter, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the language filter (dbo.Language.Id): only documents with a file in that language, shown with that file; null for every language.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Gets or sets the file type filter: pdf, word, excel or image (DocumentLimits), or null for every type.</summary>
        public string? FileType { get; set; }

        /// <summary>Gets or sets a value indicating whether only the documents the signed-in user saved are listed (the Saved entry; phase DC2).</summary>
        public bool SavedOnly { get; set; }
    }

    /// <summary>
    /// Input DTO to save (star) a live document of the parish for the signed-in user (phase DC2, section 5.4). Bound from the JSON body of
    /// DocumentCenterController.SaveCenterDocument. The user and the parish are the token's.
    /// </summary>
    public class CenterDocumentSaveDTO
    {
        /// <summary>Gets or sets the document to save.</summary>
        public int DocumentId { get; set; }
    }

    /// <summary>
    /// Query of My Downloads (phase DC2, section 5.5, BR-10): the shared paging, search (the title contains the text) and sort (newest, the default, or title).
    /// Only the signed-in user's own downloads of the last 90 days. Bound from the query string of DocumentCenterController.GetMyDownloads.
    /// </summary>
    public class MyDownloadQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One answer of an online form submission (phase DC3): the field and its value. A Multiple Choice field sends its chosen options in Values; every other
    /// field sends Value (Yes/No: "Yes" or "No"; Date: yyyy-MM-dd; Number: digits with a point as the separator).
    /// </summary>
    public class CenterFormAnswerDTO
    {
        /// <summary>Gets or sets the field (an active field of the form).</summary>
        public int FieldId { get; set; }

        /// <summary>Gets or sets the answer of any field but a Multiple Choice field, or null or empty for no answer.</summary>
        public string? Value { get; set; }

        /// <summary>Gets or sets the chosen options of a Multiple Choice field (empty for no answer).</summary>
        public List<string> Values { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to submit an online form of the Documents Center (phase DC3). Bound from the JSON body of DocumentCenterController.SubmitCenterForm. The
    /// user, the family and the parish are the token's; a user may submit the same form more than once.
    /// </summary>
    public class CenterFormSubmitDTO
    {
        /// <summary>Gets or sets the online form (a visible Online Form document).</summary>
        public int DocumentId { get; set; }

        /// <summary>Gets or sets the answers (at most DocumentFormLimits.MaxAnswers, one per field).</summary>
        public List<CenterFormAnswerDTO> Answers { get; set; } = [];
    }

    /// <summary>
    /// Query of My Form Submissions (phase DC3): the shared paging, search (the form title contains the text) and sort (newest, the default, or title).
    /// Only the signed-in user's own submissions. Bound from the query string of DocumentCenterController.GetMyFormSubmissions.
    /// </summary>
    public class MyFormSubmissionQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// What IPdfWatermarker draws on a View Only preview (phase DC4): the text (the viewer's name and the time of the view, built by the service from the
    /// token's user and the server clock), its opacity (already clamped by DocumentWatermarkSetting) and whether a footer line is added.
    /// </summary>
    public class DocumentWatermarkDTO
    {
        /// <summary>Gets or sets the watermark text, for example "Viewed by Mary Thomas · 15/12/2026 10:42 AM UTC".</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the opacity of the text (0 to 1).</summary>
        public double Opacity { get; set; }

        /// <summary>Gets or sets a value indicating whether the text is also written in a small line at the foot of every page.</summary>
        public bool IncludeFooter { get; set; }
    }
}
