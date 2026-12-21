namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the News feature shared by the Diocese and Parish portals (dbo.News and its tables, script 158). The lengths equal the columns; the
    /// validators, the parameter sizes and the file checks all use them, and the frontend mirrors them.
    /// </summary>
    public static class NewsLimits
    {
        /// <summary>The longest title (nvarchar(200)).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The longest author (nvarchar(150)).</summary>
        public const int AuthorMaxLength = 150;

        /// <summary>The longest short description (nvarchar(500)).</summary>
        public const int ShortDescriptionMaxLength = 500;

        /// <summary>The longest description after sanitizing, in characters (the column is nvarchar(max)).</summary>
        public const int DescriptionMaxLength = 100_000;

        /// <summary>The most characters of text of a description or content (News, Events, Circulars), the tags not counted (the editor's counter; owner request
        /// 2026-12-17, QA Communication report 2026-12-18).</summary>
        public const int DescriptionTextMaxLength = 1000;

        /// <summary>The longest video or source link (nvarchar(500)).</summary>
        public const int UrlMaxLength = 500;

        /// <summary>The most tags of an item.</summary>
        public const int MaxTags = 10;

        /// <summary>The longest tag (nvarchar(50)).</summary>
        public const int TagMaxLength = 50;

        /// <summary>The smallest news type (1 Vatican).</summary>
        public const int NewsTypeVatican = 1;

        /// <summary>The news type of a diocese item (2 Diocese).</summary>
        public const int NewsTypeDiocese = 2;

        /// <summary>The news type of a parish item (3 Parish), the largest.</summary>
        public const int NewsTypeParish = 3;

        /// <summary>The smallest status (1 Draft).</summary>
        public const int StatusDraft = 1;

        /// <summary>The largest status (3 Archived); 2 is Published.</summary>
        public const int StatusArchived = 3;

        /// <summary>The list source "all" of the Parish portal (own and diocese items).</summary>
        public const int SourceAll = 0;

        /// <summary>The list source "diocese" of the Parish portal, the largest (1 is the own parish).</summary>
        public const int SourceDiocese = 2;

        /// <summary>The date format of NewsDate on the wire.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The first year a date of these forms may have (a year typed as 9999 is refused, QA Communication report 2026-12-18).</summary>
        public const int DateYearMin = 1900;

        /// <summary>The last year a date of these forms may have.</summary>
        public const int DateYearMax = 2100;

        /// <summary>The time format of NewsTime on the wire.</summary>
        public const string TimeFormat = "HH:mm";

        /// <summary>The sort key of the news date (the default, latest first).</summary>
        public const string SortByNewsDate = "newsDate";

        /// <summary>The sort key of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The sort key of the publish instant.</summary>
        public const string SortByPublishAt = "publishAt";

        /// <summary>The sort key of the status.</summary>
        public const string SortByStatus = "status";

        /// <summary>The largest banner or gallery image, in bytes (5 MB).</summary>
        public const int MaxImageBytes = 5 * 1024 * 1024;

        /// <summary>The largest PDF attachment, in bytes (10 MB).</summary>
        public const int MaxAttachmentBytes = 10 * 1024 * 1024;

        /// <summary>The longest original file name (nvarchar(255)).</summary>
        public const int OriginalNameMaxLength = 255;

        /// <summary>The longest stored file name (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredNameMaxLength = 100;

        /// <summary>The longest content type (nvarchar(100)).</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>The number of leading bytes read to recognise a PNG, JPEG or PDF file.</summary>
        public const int SignatureLength = 8;

        /// <summary>The PNG file signature.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>The JPEG file signature.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>The PDF file signature (%PDF-).</summary>
        public static ReadOnlySpan<byte> PdfSignature => [0x25, 0x50, 0x44, 0x46, 0x2D];

        /// <summary>The PNG file extension.</summary>
        public const string PngExtension = ".png";

        /// <summary>The JPEG file extension the stored names use.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The PDF file extension.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The News menu feature of the Diocese portal (Diocese.ModuleFeature 59, DioceseFeature.News; script 158).</summary>
        public const int DioceseNewsFeatureId = 59;

        /// <summary>The News menu feature of the Parish portal (Parish.ModuleFeature 114, ParishFeature.News; script 158).</summary>
        public const int ParishNewsFeatureId = 114;

        /// <summary>The access right Read/Write of a menu feature (Diocese.ModuleRight and Parish.ModuleRight AccessRight 1): the caller may manage the News feature.</summary>
        public const int ReadWriteAccessRight = 1;

        /// <summary>The kind dbo.usp_NewsConversion_Manage action 2 gives the banner of the source event (its files keep ChurchEventFileKind 1 and 2).</summary>
        public const int SourceBannerKind = 0;
    }

    /// <summary>
    /// The kinds of the files of an item (dbo.NewsFile.Kind). The values are stored and never change.
    /// </summary>
    public enum NewsFileKind
    {
        /// <summary>A gallery image (PNG or JPEG, at most 5 MB, at most 20 per item).</summary>
        Image = 1,

        /// <summary>A PDF attachment (at most 10 MB, at most 10 per item).</summary>
        Attachment = 2
    }

    /// <summary>
    /// The portal a News request comes through, fixed by the calling controller (never taken from the token or the request): it selects the right check (the portal's
    /// usp_ModuleRight_GetAccess and News feature) and the token must belong to it (a Diocese portal token has no parish, a Parish portal token has one).
    /// </summary>
    public enum NewsPortal
    {
        /// <summary>The Diocese portal (Diocese API, NewsController, feature 59).</summary>
        Diocese = 1,

        /// <summary>The Parish portal (Parish API, NewsController, feature 114).</summary>
        Parish = 2
    }
}
