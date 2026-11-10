namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Liturgy Calendar reading form and its queries (the legacy add reading page with the defects of the inventory fixed, decisions D-C6 to D-C8). The
    /// title length equals the column type of ParishAcutis.LiturgyReading (script 040); the readings are nvarchar(max) columns, so their limit is a rule of the
    /// server, not of the column. The validator is authoritative and the frontend schema mirrors these values.
    /// </summary>
    public static class LiturgyReadingLimits
    {
        /// <summary>The longest title (ParishAcutis.LiturgyReading.LiturgyTitle nvarchar(500)); the legacy form allowed 50 characters and letters only.</summary>
        public const int TitleMaxLength = 500;

        /// <summary>
        /// The longest text of any reading column (first reading, psalms, second reading, alleluia, gospel, day of special, notes), in characters. The column is nvarchar(max); the
        /// limit is high enough for the longest Passion gospel (about 12,000 characters) and low enough to keep a request and a row small. The legacy form allowed 500.
        /// </summary>
        public const int TextMaxLength = 20_000;

        /// <summary>The earliest reading date the form accepts (the year); any date up to the latest year is allowed, including a future one (legacy defect F-6).</summary>
        public const int MinYear = 1900;

        /// <summary>The latest reading date the form accepts (the year).</summary>
        public const int MaxYear = 2100;

        /// <summary>The longest calendar window in days, both ends included (a month view shows at most six weeks; two months leave room for a paging calendar).</summary>
        public const int CalendarMaxDays = 62;

        /// <summary>The length the grid shows of the first reading and the gospel (the procedure cuts the text to this and ends a longer one with an ellipsis).</summary>
        public const int ListTextLength = 200;

        /// <summary>The SQL parameter size of a reading text: -1 is nvarchar(max).</summary>
        public const int TextSqlSize = -1;
    }
}
