namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.News
{
    /// <summary>
    /// One row of the news list (dbo.usp_News_Manage ActionId 5): the columns every answer of an item shows. The dates are text on the wire: NewsDate yyyy-MM-dd, NewsTime
    /// HH:mm, PublishAt and ExpiresAt ISO 8601 UTC ending in Z (the procedure formats them).
    /// </summary>
    public class NewsListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type: 1 Vatican, 2 Diocese, 3 Parish.</summary>
        public int NewsType { get; set; }

        /// <summary>Gets or sets the date as yyyy-MM-dd.</summary>
        public string NewsDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the time as HH:mm, or null.</summary>
        public string? NewsTime { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the publish instant (ISO 8601 UTC, ending in Z).</summary>
        public string PublishAt { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry instant (ISO 8601 UTC, ending in Z), or null.</summary>
        public string? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is a diocese item (read only in the Parish portal).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change the item (its own scope and Read/Write on the feature).</summary>
        public bool IsEditable { get; set; }

        /// <summary>Gets or sets a value indicating whether the item has a banner.</summary>
        public bool HasBanner { get; set; }

        /// <summary>Gets or sets the number of users the diocese item is meant for (Diocese portal only; null for a parish item or a Parish portal caller).</summary>
        public int? AudienceCount { get; set; }

        /// <summary>Gets or sets the number of those users who opened the item (Diocese portal only; null for a parish item or a Parish portal caller).</summary>
        public int? ViewedCount { get; set; }
    }

    /// <summary>
    /// The reach of one diocese news item (dbo.usp_NewsView_Manage ActionId 2): the users it is meant for and how many of them opened it.
    /// </summary>
    public class NewsReachResult
    {
        /// <summary>Gets or sets the news item.</summary>
        public int NewsId { get; set; }

        /// <summary>Gets or sets the active users of the target parishes holding one of the item's roles (every role when it has none).</summary>
        public int AudienceCount { get; set; }

        /// <summary>Gets or sets the audience users who opened the item.</summary>
        public int ViewedCount { get; set; }
    }

    /// <summary>
    /// The item of GetNewsById (dbo.usp_News_Manage ActionId 4, first result set): the list columns and every other column of the form and the view. It has its own type
    /// so that the list call and the by-id call of the procedure never share a cached Dapper command setup.
    /// </summary>
    public class NewsResult: NewsListResult
    {
        /// <summary>Gets or sets the parish of a parish item, or null for a diocese item.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the author, or null.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets the short description (plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the description (sanitized rich text).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the video link, or null.</summary>
        public string? VideoUrl { get; set; }

        /// <summary>Gets or sets the source link, or null.</summary>
        public string? SourceUrl { get; set; }

        /// <summary>Gets or sets the original name of the banner, or null.</summary>
        public string? BannerOriginalName { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese item reaches every parish.</summary>
        public bool AllParishes { get; set; }
    }

    /// <summary>
    /// An identifier and a name: a target parish, an audience role, or a parish or role of the options.
    /// </summary>
    public class NewsLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A category of the options: system categories (offered in every diocese) are read only.
    /// </summary>
    public class NewsCategoryOptionResult: NewsLookupResult
    {
        /// <summary>Gets or sets a value indicating whether the category is a system category.</summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// A gallery image or an attachment of an item (the bytes are served by GetFile).
    /// </summary>
    public class NewsFileResult
    {
        /// <summary>Gets or sets the identifier of the file.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 gallery image, 2 attachment.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets the order inside its kind.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The answer of GetNewsById: the item, its target parishes (Diocese portal), its audience roles, its tags and its files in one call.
    /// </summary>
    public class NewsDetailResult
    {
        /// <summary>Gets or sets the item.</summary>
        public NewsResult Item { get; set; } = new();

        /// <summary>Gets or sets the target parishes of a diocese item (empty for all parishes, a parish item, or a Parish portal caller).</summary>
        public List<NewsLookupResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the audience roles (empty: every user of the scope).</summary>
        public List<NewsLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the tags.</summary>
        public List<string> Tags { get; set; } = [];

        /// <summary>Gets or sets the gallery images and attachments.</summary>
        public List<NewsFileResult> Files { get; set; } = [];
    }

    /// <summary>
    /// The answer of GetNewsOptions: the categories, the roles and (Diocese portal) the parishes the form offers.
    /// </summary>
    public class NewsOptionsResult
    {
        /// <summary>Gets or sets the categories offered to the diocese.</summary>
        public List<NewsCategoryOptionResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the audience roles offered by the portal.</summary>
        public List<NewsLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the live main parishes of the diocese (Diocese portal; empty for the Parish portal).</summary>
        public List<NewsLookupResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// One user to mail about a new news item of a category they follow (Parish.usp_NewsCategoryAlert_Send, script 698).
    /// </summary>
    public class NewsAlertRecipientResult
    {
        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name, or null.</summary>
        public string? FirstName { get; set; }
    }

    /// <summary>
    /// The outcome row of the insert, update, delete and add-file actions of dbo.usp_News_Manage.
    /// </summary>
    public class NewsSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an insert or a file add (positive), 1 after an update or delete, or a NewsSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove-file action (dbo.usp_News_Manage ActionId 8): the result and the stored file the service deletes.
    /// </summary>
    public class NewsFileRemoveResult: NewsSaveResult
    {
        /// <summary>Gets or sets the stored name of the removed file, or null.</summary>
        public string? StoredName { get; set; }
    }

    /// <summary>
    /// The outcome row of the set-banner action (dbo.usp_News_Manage ActionId 10): the result and the replaced or removed banner the service deletes.
    /// </summary>
    public class NewsBannerChangeResult: NewsSaveResult
    {
        /// <summary>Gets or sets the stored name of the replaced or removed banner, or null.</summary>
        public string? PreviousStoredName { get; set; }
    }

    /// <summary>
    /// A stored file of a visible item (dbo.usp_News_Manage ActionId 9): the name under the News folder, the original name and the content type.
    /// </summary>
    public class NewsStoredFileResult
    {
        /// <summary>Gets or sets the stored file name.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the original file name.</summary>
        public string? OriginalName { get; set; }

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// A file of the event a converted news item came from (dbo.usp_NewsConversion_Manage ActionId 2): the kind, the names under the Events folder, the content type and the
    /// size, which the service copies into the News folder.
    /// </summary>
    public class NewsSourceFileResult: NewsStoredFileResult
    {
        /// <summary>Gets or sets the kind: 0 the banner, 1 a gallery image, 2 the flyer (ChurchEventFileKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the size in bytes, or null for the banner.</summary>
        public int? SizeBytes { get; set; }
    }

    /// <summary>
    /// The outcome row of converting an event (dbo.usp_NewsConversion_Manage ActionId 1): the result and the news item it made, or the one made from the event earlier.
    /// </summary>
    public class NewsConversionResult: NewsSaveResult
    {
        /// <summary>Gets or sets the new news item (Result 1), the existing one (Result -9, already converted), or null.</summary>
        public int? NewsId { get; set; }
    }

    /// <summary>
    /// The result codes of dbo.usp_News_Manage (an insert or a file add returns the new id when positive) and of dbo.usp_NewsConversion_Manage.
    /// </summary>
    public enum NewsSaveStatus
    {
        /// <summary>The event has not finished yet (its last date, or the end of its repeats, is today or later): it cannot be converted.</summary>
        EventNotFinished = -11,

        /// <summary>The event is not Published: it cannot be converted.</summary>
        EventNotPublished = -10,

        /// <summary>The event was already converted: a live news item made from it exists.</summary>
        AlreadyConverted = -9,

        /// <summary>The item has the most files of the kind (20 gallery images, 10 attachments).</summary>
        TooManyFiles = -8,

        /// <summary>A target parish is not a live main parish of the diocese, or a diocese item has no target parish and is not for all parishes.</summary>
        ParishInvalid = -7,

        /// <summary>An audience role is not offered by the portal.</summary>
        RoleInvalid = -6,

        /// <summary>The category is not a live system category or one of the diocese.</summary>
        CategoryInvalid = -5,

        /// <summary>The news type is not allowed for the portal.</summary>
        NewsTypeInvalid = -2,

        /// <summary>The item is not one the caller may change (another scope, deleted, missing, or no Read/Write right), or a removal found no file.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
