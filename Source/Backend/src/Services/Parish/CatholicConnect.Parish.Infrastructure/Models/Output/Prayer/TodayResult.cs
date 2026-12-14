namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The first result set of the Today procedure: the server's date (merged into <see cref="TodayResult"/>).
    /// </summary>
    public class TodayHeaderRow
    {
        /// <summary>Gets or sets the date of today (the server's UTC date).</summary>
        public DateTime TodayDate { get; set; }
    }

    /// <summary>
    /// The candle figures of the Today procedure (merged into <see cref="TodayResult"/>).
    /// </summary>
    public class TodayCandleRow
    {
        /// <summary>Gets or sets the number of candles burning in the parish.</summary>
        public int BurningCandleCount { get; set; }

        /// <summary>Gets or sets when the caller's own burning candle goes out, or null when the caller has none burning.</summary>
        public DateTime? MyCandleExpiresAt { get; set; }
    }

    /// <summary>
    /// The liturgical day of today.
    /// </summary>
    public class LiturgicalDayResult
    {
        /// <summary>Gets or sets the title of the day (the feast or the weekday).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short name shown in the page header.</summary>
        public string ShortName { get; set; } = string.Empty;

        /// <summary>Gets or sets the season and week ("Advent, Week 2").</summary>
        public string Season { get; set; } = string.Empty;

        /// <summary>Gets or sets the liturgical colour.</summary>
        public string Colour { get; set; } = string.Empty;

        /// <summary>Gets or sets the quotation of the day.</summary>
        public string Quote { get; set; } = string.Empty;

        /// <summary>Gets or sets the source of the quotation.</summary>
        public string QuoteSource { get; set; } = string.Empty;

        /// <summary>Gets or sets the details line (obligation, colour, Mass times).</summary>
        public string Details { get; set; } = string.Empty;
    }

    /// <summary>
    /// The novena the caller is praying today.
    /// </summary>
    public class TodayNovenaResult
    {
        /// <summary>Gets or sets the novena identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets today's day of the novena.</summary>
        public int DayNumber { get; set; }

        /// <summary>Gets or sets the number of days of the novena.</summary>
        public int TotalDays { get; set; }
    }

    /// <summary>
    /// The prayer of the day (the Angelus).
    /// </summary>
    public class DailyPrayerResult
    {
        /// <summary>Gets or sets the title of the prayer.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the text of the prayer, with line breaks.</summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// The saint of the day (the General Roman Calendar entry of today's month and day).
    /// </summary>
    public class SaintOfDayResult
    {
        /// <summary>Gets or sets the name of the saint or of the feast.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the title ("Bishop and Doctor of the Church"), empty when none.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the rank of the celebration (Solemnity, Feast, Memorial, Optional Memorial).</summary>
        public string Rank { get; set; } = string.Empty;

        /// <summary>Gets or sets a short life of the saint in plain text.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets what the saint is patron of, empty when none.</summary>
        public string Patronage { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Today tab: the liturgical day, the saint of the day, the candles, the caller's novena and the prayer of the day.
    /// </summary>
    public class TodayResult: TodayHeaderRow
    {
        /// <summary>Gets or sets the liturgical day, or null when none is loaded.</summary>
        public LiturgicalDayResult? LiturgicalDay { get; set; }

        /// <summary>Gets or sets the number of candles burning in the parish.</summary>
        public int BurningCandleCount { get; set; }

        /// <summary>Gets or sets when the caller's own candle goes out, or null.</summary>
        public DateTime? MyCandleExpiresAt { get; set; }

        /// <summary>Gets or sets the novena the caller is praying today, or null.</summary>
        public TodayNovenaResult? Novena { get; set; }

        /// <summary>Gets or sets the Angelus, or null when none is loaded.</summary>
        public DailyPrayerResult? Angelus { get; set; }

        /// <summary>Gets or sets the saint of the day, or null when today has no entry.</summary>
        public SaintOfDayResult? Saint { get; set; }
    }
}
