namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the newsletters (Parish.Newsletter, script 093, decision P57): the name, one PDF, JPEG or PNG file of at most 5 MB, and the list filter.
    /// The file signatures and extensions are those of the meeting attachments (MeetingLimits, PDF) and the banner images (ParishSettingLimits, PNG and JPEG).
    /// The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class NewsletterLimits
    {
        /// <summary>The longest newsletter name (nvarchar(200)).</summary>
        public const int NameMaxLength = 200;

        /// <summary>The largest file accepted, in bytes (5 MB; it fits the int column SizeBytes).</summary>
        public const int MaxFileBytes = 5 * 1024 * 1024;

        /// <summary>The longest original file name stored with a newsletter (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of a newsletter (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;

        /// <summary>The longest content type (nvarchar(50)).</summary>
        public const int ContentTypeMaxLength = 50;

        /// <summary>The longest span of the list filter, in days counted inclusively (one year, a leap year included).</summary>
        public const int RangeMaxDays = 366;

        /// <summary>The sort key of the start date (the default, latest first).</summary>
        public const string SortByDateFrom = "dateFrom";

        /// <summary>The sort key of the name.</summary>
        public const string SortByName = "name";
    }
}
