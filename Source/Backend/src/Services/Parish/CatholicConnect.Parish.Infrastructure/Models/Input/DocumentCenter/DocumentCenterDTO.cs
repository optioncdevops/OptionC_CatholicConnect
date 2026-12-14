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
}
