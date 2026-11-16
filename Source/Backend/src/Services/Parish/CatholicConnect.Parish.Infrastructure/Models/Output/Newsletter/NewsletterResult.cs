namespace CatholicConnect.Parish.Infrastructure.Models.Output.Newsletter
{
    /// <summary>
    /// The file columns of a newsletter the grid, the form and the download share.
    /// </summary>
    public class NewsletterFileBaseResult
    {
        /// <summary>Gets or sets the client's file name (shown only).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type (application/pdf, image/jpeg or image/png).</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// One newsletter (Parish.usp_Newsletter_Manage ActionId 4, and each row of ActionId 5): the name, the days and the file; the stored file name never
    /// leaves the server.
    /// </summary>
    public class NewsletterResult: NewsletterFileBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the newsletter name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the newsletter.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the newsletter, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the size of the file in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The file of one newsletter (Parish.usp_Newsletter_Manage ActionId 6): the stored file name and the shared file columns.
    /// </summary>
    public class NewsletterFileResult: NewsletterFileBaseResult
    {
        /// <summary>Gets or sets the file name under the newsletter folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_Newsletter_Manage.
    /// </summary>
    public class NewsletterSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a NewsletterSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the file an update replaced (the service deletes it), or null when the file is kept or the action is not an update.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Newsletter_Manage.
    /// </summary>
    public enum NewsletterSaveStatus
    {
        /// <summary>The parish has a live newsletter with the name.</summary>
        Exists = -99,

        /// <summary>Not found (the parish is gone, or the row is not a live newsletter of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
