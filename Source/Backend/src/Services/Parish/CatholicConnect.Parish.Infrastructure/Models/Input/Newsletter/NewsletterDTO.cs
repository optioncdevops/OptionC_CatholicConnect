namespace CatholicConnect.Parish.Infrastructure.Models.Input.Newsletter
{
    /// <summary>
    /// The fields every newsletter save sends (add and update): the name (unique in the parish), the days and the file. The parish and the user are the
    /// token's. Bound from a multipart form.
    /// </summary>
    public class NewsletterBaseDTO
    {
        /// <summary>Gets or sets the newsletter name (required, at most 200 characters).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the newsletter (required).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the newsletter, or null (not before DateFrom).</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the file: a PDF, JPEG or PNG file of at most 5 MB (required on an add; on an update none keeps the current file).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO to add a newsletter of the parish: the shared fields with the file. Bound from the multipart form of NewsletterController.SaveNewsletter.
    /// </summary>
    public class NewsletterDTO: NewsletterBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a newsletter of the parish: the shared fields and the identifier; the file is optional. Bound from the multipart form of
    /// NewsletterController.UpdateNewsletter.
    /// </summary>
    public class NewsletterUpdateDTO: NewsletterBaseDTO
    {
        /// <summary>Gets or sets the identifier of the newsletter to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the newsletters: the shared paging, search (prefix of the name) and sort (dateFrom, the default, latest first, or name), and an optional range
    /// of days (both or neither; a newsletter is listed when its first or its last day falls inside it). Bound from the query string of
    /// NewsletterController.GetNewsletters.
    /// </summary>
    public class NewsletterQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the range, or null for all the newsletters.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day of the range, or null for all the newsletters.</summary>
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// The file columns the service sends after it stored the file: the client's file name (shown only), the server's file name, the content type taken from
    /// the file's signature and the size.
    /// </summary>
    public class NewsletterFileDTO
    {
        /// <summary>Gets or sets the client's file name (without a path, at most 255 characters).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose under the newsletter folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type derived from the file's signature (application/pdf, image/jpeg or image/png).</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes (at most NewsletterLimits.MaxFileBytes).</summary>
        public int SizeBytes { get; set; }
    }
}
