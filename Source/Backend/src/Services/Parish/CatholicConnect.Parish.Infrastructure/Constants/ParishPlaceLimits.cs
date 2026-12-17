namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the parish profile and mission parish forms. The lengths equal the dbo.Parish columns (script 013) and the rules of the Diocese
    /// portal's parish forms (the legacy forms asked for 10 digits in a phone and the United States zip format). The validator is authoritative
    /// and the frontend schema mirrors these values.
    /// </summary>
    public static class ParishPlaceLimits
    {
        /// <summary>The longest parish or mission parish code (dbo.Parish.Code nvarchar(20)).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The start of a parish code the data migration generated; such a code means nothing to a user and is never returned (owner decision 2026-12-16).</summary>
        public const string MigratedCodePrefix = "MIG-";

        /// <summary>The longest name and patron (nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest address line and landmark (nvarchar(255)).</summary>
        public const int AddressMaxLength = 255;

        /// <summary>The longest city (nvarchar(100)).</summary>
        public const int CityMaxLength = 100;

        /// <summary>The longest zip code (nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The longest phone number (nvarchar(20)).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest e-mail address and website (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest notes (dbo.Parish.Notes is nvarchar(max); plain text).</summary>
        public const int NotesMaxLength = 4000;

        /// <summary>The longest history before sanitising (dbo.Parish.History is nvarchar(max); rich text, so the limit is generous but bounded).</summary>
        public const int HistoryMaxLength = 20000;

        /// <summary>The largest logo in bytes (1 MB).</summary>
        public const int LogoMaxBytes = 1_048_576;

        /// <summary>The longest stored logo file name (dbo.Parish.LogoFileName nvarchar(255)).</summary>
        public const int LogoFileNameMaxLength = 255;

        /// <summary>The farthest a local calendar can be ahead of UTC (UTC+14): a date "today" anywhere on earth is not in the future.</summary>
        public const int LatestUtcOffsetHours = 14;

        /// <summary>The farthest a local calendar can be behind UTC (UTC-12): a date "today" anywhere on earth is not in the past.</summary>
        public const int EarliestUtcOffsetHours = 12;

        /// <summary>The parameter size of an nvarchar(max) column such as History (ADO.NET's -1), so sanitised rich text is never cut.</summary>
        public const int UnboundedTextSize = -1;
    }
}
