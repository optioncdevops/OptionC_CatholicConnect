namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the badge templates and the badge printing (phase 6). The lengths equal the columns of Event.BadgeTemplate (script 097); the validators are authoritative and
    /// the frontend schemas mirror these values.
    /// </summary>
    public static class BadgeLimits
    {
        /// <summary>The longest template title (Event.BadgeTemplate.Title nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest badge text (Event.BadgeTemplate.BodyText nvarchar(500)).</summary>
        public const int BodyMaxLength = 500;

        /// <summary>The format of a text colour: a hash and six hexadecimal digits.</summary>
        public const string ColorPattern = "^#[0-9A-Fa-f]{6}$";

        /// <summary>The length of a text colour (Event.BadgeTemplate.TextColor char(7)).</summary>
        public const int ColorLength = 7;

        /// <summary>The colour a badge text falls back to when a stored colour is not valid.</summary>
        public const string DefaultColor = "#000000";

        /// <summary>The smallest font size in points.</summary>
        public const int FontSizeMin = 12;

        /// <summary>The largest font size in points.</summary>
        public const int FontSizeMax = 48;

        /// <summary>The alignment left.</summary>
        public const int AlignmentLeft = 1;

        /// <summary>The alignment centre.</summary>
        public const int AlignmentCenter = 2;

        /// <summary>The alignment right.</summary>
        public const int AlignmentRight = 3;

        /// <summary>The most people of one print.</summary>
        public const int KeysMax = 200;

        /// <summary>The format of a badge key: A (attendee) or S (speaker) and the identifier.</summary>
        public const string KeyPattern = "^[AS][0-9]{1,9}$";

        /// <summary>The role filter value for everybody.</summary>
        public const int RoleAll = 0;

        /// <summary>The role filter value for the speakers (the highest role).</summary>
        public const int RoleMax = 2;

        /// <summary>The longest background file name stored (Event.BadgeTemplate.BackgroundFile nvarchar(260)).</summary>
        public const int StoredFileNameMaxLength = 260;

        /// <summary>The media type of a printable badge document.</summary>
        public const string HtmlContentType = "text/html; charset=utf-8";

        /// <summary>The name shown on the sample badge of a preview.</summary>
        public const string SampleName = "Sample Person";

        /// <summary>The role shown on the sample badge of a preview.</summary>
        public const string SampleRole = "Participant";
    }
}
