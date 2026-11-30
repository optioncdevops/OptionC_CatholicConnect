namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.News
{
    /// <summary>
    /// Input DTO to add a news item (Diocese and Parish portals). Bound from the JSON body of SaveNews. The diocese, the parish, the author of the row and the right
    /// come from the token, never from this body; the Parish portal ignores AllParishes and ParishIds (a parish item reaches its own parish only).
    /// </summary>
    public class NewsDTO
    {
        /// <summary>Gets or sets the category (a live system category or one of the diocese).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the type: 1 Vatican, 2 Diocese (Diocese portal), 3 Parish (Parish portal).</summary>
        public int NewsType { get; set; }

        /// <summary>Gets or sets the title (required, at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the news as yyyy-MM-dd (required).</summary>
        public string NewsDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the time of the news as HH:mm, or null for none.</summary>
        public string? NewsTime { get; set; }

        /// <summary>Gets or sets the author, or null (at most 150 characters).</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets the short description (required, at most 500 characters, plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the description: rich text, sanitized by the service before it is saved (at most 100,000 characters after sanitizing).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the absolute http or https link of a video, or null.</summary>
        public string? VideoUrl { get; set; }

        /// <summary>Gets or sets the absolute http or https link of the source, or null.</summary>
        public string? SourceUrl { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the instant the item is published from (ISO 8601, UTC; required).</summary>
        public DateTimeOffset? PublishAt { get; set; }

        /// <summary>Gets or sets the instant the item expires at (ISO 8601, UTC; after PublishAt), or null for no end.</summary>
        public DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese item reaches every parish of the diocese (Diocese portal only).</summary>
        public bool AllParishes { get; set; }

        /// <summary>Gets or sets the target parishes of a diocese item when AllParishes is false (Diocese portal only).</summary>
        public List<int> ParishIds { get; set; } = [];

        /// <summary>Gets or sets the audience roles; none means every user of the scope.</summary>
        public List<int> RoleIds { get; set; } = [];

        /// <summary>Gets or sets the tags (at most 10, each 1 to 50 characters, distinct).</summary>
        public List<string> Tags { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update a news item: the same values plus the identifier. Bound from the JSON body of UpdateNews.
    /// </summary>
    public class NewsUpdateDTO: NewsDTO
    {
        /// <summary>Gets or sets the identifier of the item to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the news list: the shared paging, search (prefix of the title) and sort (newsDate, title, publishAt, status) and the filters. Bound from the query string
    /// of GetNewsList.
    /// </summary>
    public class NewsQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category to list, or null for all.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the status to list (1 Draft, 2 Published, 3 Archived), or null for all.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets the type to list (1 Vatican, 2 Diocese, 3 Parish), or null for all.</summary>
        public int? NewsType { get; set; }

        /// <summary>Gets or sets the featured filter, or null for all.</summary>
        public bool? IsFeatured { get; set; }

        /// <summary>Gets or sets the source of the Parish portal list: 0 all, 1 the own parish, 2 the diocese; null is all (ignored by the Diocese portal).</summary>
        public int? Source { get; set; }
    }

    /// <summary>
    /// Input DTO of the banner upload: the item and one PNG or JPEG image of at most 5 MB. Bound from the multipart form of UploadBanner.
    /// </summary>
    public class NewsBannerUploadDTO
    {
        /// <summary>Gets or sets the identifier of the item.</summary>
        public int NewsId { get; set; }

        /// <summary>Gets or sets the image (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of a file upload: the item, the kind (1 gallery image: PNG or JPEG of at most 5 MB; 2 attachment: PDF of at most 10 MB) and the file. Bound from the
    /// multipart form of UploadFile.
    /// </summary>
    public class NewsFileUploadDTO: NewsBannerUploadDTO
    {
        /// <summary>Gets or sets the kind: 1 gallery image, 2 attachment.</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// The stored file the service hands to the repository after it saved the bytes: the item, the kind, the names, the content type and the size (never a value of the
    /// client: the stored name and the content type are chosen by the server from the file's signature).
    /// </summary>
    public class NewsFileStoreDTO
    {
        /// <summary>Gets or sets the identifier of the item.</summary>
        public int NewsId { get; set; }

        /// <summary>Gets or sets the kind (NewsFileKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name, without a folder.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen file name under the News folder.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type taken from the signature.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The body of ConvertEventToNews: the finished, published event of the caller's scope to convert and the news category the new draft item gets.
    /// </summary>
    public class NewsConvertEventDTO
    {
        /// <summary>Gets or sets the identifier of the event (dbo.ChurchEvent.Id).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the news category of the new item (a live system category or one of the diocese).</summary>
        public int CategoryId { get; set; }
    }
}
