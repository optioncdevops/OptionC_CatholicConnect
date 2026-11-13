namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the daily readings (the columns of Parish.DailyReading, script 088, and the legacy form). The validator is authoritative and the frontend
    /// mirrors these values.
    /// </summary>
    public static class DailyReadingLimits
    {
        /// <summary>The longest title (nvarchar(50)).</summary>
        public const int TitleMaxLength = 50;

        /// <summary>The longest book name (nvarchar(50)).</summary>
        public const int BookNameMaxLength = 50;

        /// <summary>The longest Bible verse (nvarchar(15)).</summary>
        public const int BibleVerseMaxLength = 15;

        /// <summary>The longest reference (nvarchar(50)).</summary>
        public const int ReferenceMaxLength = 50;

        /// <summary>The longest content accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int ContentMaxLength = 20000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }

    /// <summary>
    /// The limits of the song library (the columns of Parish.Song, script 088, Parish.SongCategory, script 058, and the legacy form).
    /// </summary>
    public static class SongLimits
    {
        /// <summary>The longest song title (nvarchar(50)).</summary>
        public const int TitleMaxLength = 50;

        /// <summary>The longest link (nvarchar(1000)).</summary>
        public const int LinkMaxLength = 1000;

        /// <summary>The longest lyrics accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int LyricsMaxLength = 20000;

        /// <summary>The longest category name (Parish.SongCategory.Name, nvarchar(100)).</summary>
        public const int CategoryNameMaxLength = 100;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;
    }
}
