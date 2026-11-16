namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the pastor message (Parish.PastorMessage, script 092). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PastorMessageLimits
    {
        /// <summary>The longest message accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int MessageMaxLength = 20000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }

    /// <summary>
    /// The limits of the announcements (dbo.Announcement and dbo.AnnouncementAudience, script 092). The validator is authoritative and the frontend mirrors
    /// these values.
    /// </summary>
    public static class AnnouncementLimits
    {
        /// <summary>The longest title (nvarchar(200)).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The longest content accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int ContentMaxLength = 20000;

        /// <summary>The most audiences one announcement may address.</summary>
        public const int AudiencesMax = 20;

        /// <summary>The longest span of the list filter, in days counted inclusively (one year, a leap year included).</summary>
        public const int RangeMaxDays = 366;

        /// <summary>The sort key of the start date (the default, latest first).</summary>
        public const string SortByDateFrom = "dateFrom";

        /// <summary>The sort key of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }
}
