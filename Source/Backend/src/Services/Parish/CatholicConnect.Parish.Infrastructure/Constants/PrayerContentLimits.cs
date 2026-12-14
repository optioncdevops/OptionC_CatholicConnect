namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the staff Prayer Content features (livestream events, videos, adoration hours). They equal the column sizes of script 865; the validators and the
    /// frontend validators use the same numbers.
    /// </summary>
    public static class PrayerContentLimits
    {
        /// <summary>Maximum length of a title (Title nvarchar(200)).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>Maximum length of a video subtitle (Subtitle nvarchar(200)).</summary>
        public const int SubtitleMaxLength = 200;

        /// <summary>Maximum length of the presider (Presider nvarchar(100)).</summary>
        public const int PresiderMaxLength = 100;

        /// <summary>Maximum length of the schedule text of an event (WhenText nvarchar(100)).</summary>
        public const int WhenTextMaxLength = 100;

        /// <summary>Maximum length of an event tag or a video category (nvarchar(50)).</summary>
        public const int TagMaxLength = 50;

        /// <summary>Maximum length of a stream, replay or video address (nvarchar(500)).</summary>
        public const int UrlMaxLength = 500;

        /// <summary>Maximum length of an adoration location (Location nvarchar(100)).</summary>
        public const int LocationMaxLength = 100;

        /// <summary>Sort column name: the start of a livestream event.</summary>
        public const string SortByStartsAt = "startsAt";

        /// <summary>Sort column name: the title of an event or a video.</summary>
        public const string SortByTitle = "title";

        /// <summary>Sort column name: the publication date of a video.</summary>
        public const string SortByPublishedOn = "publishedOn";

        /// <summary>Sort column name: the kind of a video.</summary>
        public const string SortByKind = "kind";

        /// <summary>Sort column name: the day of an adoration hour.</summary>
        public const string SortByDate = "date";

        /// <summary>Sort column name: the start hour of an adoration hour.</summary>
        public const string SortByHour = "hour";

        /// <summary>The last hour of a day an adoration hour can start (23).</summary>
        public const int LastHour = 23;

        /// <summary>Maximum length of a scripture reference (Reference nvarchar(100)).</summary>
        public const int ReferenceMaxLength = 100;

        /// <summary>Maximum length of a reading summary (Summary nvarchar(300)).</summary>
        public const int SummaryMaxLength = 300;

        /// <summary>Maximum length of the text of a reading (Text nvarchar(4000)).</summary>
        public const int ReadingTextMaxLength = 4000;

        /// <summary>Maximum length of the translation credit (TextNote nvarchar(200)).</summary>
        public const int TextNoteMaxLength = 200;

        /// <summary>Maximum length of a plan, novena or resource title (nvarchar(150)).</summary>
        public const int ShortTitleMaxLength = 150;

        /// <summary>Maximum length of a plan or resource description (nvarchar(300)).</summary>
        public const int DescriptionMaxLength = 300;

        /// <summary>Maximum number of passages of a reading plan.</summary>
        public const int PlanItemsMaxCount = 366;

        /// <summary>Maximum length of the prayer of a novena (Prayer nvarchar(2000)).</summary>
        public const int PrayerMaxLength = 2000;

        /// <summary>Maximum length of the note of a novena (Note nvarchar(300)).</summary>
        public const int NoteMaxLength = 300;

        /// <summary>Maximum length of the feast note of a novena (FeastNote nvarchar(200)).</summary>
        public const int FeastNoteMaxLength = 200;

        /// <summary>The most days a novena can span, counted from the start date to the end date (the table allows fewer than 60 days).</summary>
        public const int NovenaMaxSpanDays = 59;

        /// <summary>Maximum length of the short name of a liturgical day (nvarchar(100)).</summary>
        public const int ShortNameMaxLength = 100;

        /// <summary>Maximum length of the season of a liturgical day (nvarchar(100)).</summary>
        public const int SeasonMaxLength = 100;

        /// <summary>Maximum length of the colour of a liturgical day (nvarchar(30)).</summary>
        public const int ColourMaxLength = 30;

        /// <summary>Maximum length of the quote of a liturgical day (nvarchar(500)).</summary>
        public const int QuoteMaxLength = 500;

        /// <summary>Maximum length of the quote source (nvarchar(100)).</summary>
        public const int QuoteSourceMaxLength = 100;

        /// <summary>Maximum length of the details of a liturgical day (nvarchar(500)).</summary>
        public const int DetailsMaxLength = 500;

        /// <summary>The highest Mass reading kind (1 first reading to 5 gospel).</summary>
        public const int ReadingKindMax = 5;

        /// <summary>The largest resource file accepted, in bytes (10 MB).</summary>
        public const int ResourceFileMaxBytes = 10_485_760;

        /// <summary>Maximum length of the original or stored name of a resource file (OriginalFileName and StoredFileName nvarchar(260), script 871).</summary>
        public const int ResourceFileNameMaxLength = 260;

        /// <summary>The highest resource kind (1 link, 2 parish item).</summary>
        public const int ResourceKindMax = 2;

        /// <summary>Sort column name: the start date of a plan or novena.</summary>
        public const string SortByStartDate = "startDate";

        /// <summary>Sort column name: the scripture reference of a reading.</summary>
        public const string SortByReference = "reference";

        /// <summary>Sort column name: the order of a resource.</summary>
        public const string SortBySortOrder = "sortOrder";

        /// <summary>Maximum length of the schedule text of a rosary gathering (WhenText nvarchar(150)).</summary>
        public const int GatheringWhenMaxLength = 150;

        /// <summary>Maximum length of the tag of a rosary gathering (Tag nvarchar(30)).</summary>
        public const int GatheringTagMaxLength = 30;

        /// <summary>Sort column name: the name of a person.</summary>
        public const string SortByName = "name";

        /// <summary>Sort column name: when a person joined.</summary>
        public const string SortByJoinedAt = "joinedAt";
    }
}
