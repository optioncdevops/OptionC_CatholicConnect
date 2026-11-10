namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.LiturgyReading
{
    /// <summary>
    /// The editable columns of a liturgy reading, as the JSON body of the add reading form (SaveReading); the update adds the identifier. The audit columns, the
    /// deleted flag and every user identifier are never part of it (the creator and updater are the signed-in user). Line breaks inside a text are kept.
    /// </summary>
    public class LiturgyReadingDTO
    {
        /// <summary>
        /// Gets or sets the day of the reading (sent as yyyy-MM-dd); any date from 1900 to 2100 is allowed, a future date included; one reading per date.
        /// </summary>
        public DateOnly? LiturgyDate { get; set; }

        /// <summary>
        /// Gets or sets the title (free text, digits and punctuation allowed).
        /// </summary>
        public string LiturgyTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first reading (required).
        /// </summary>
        public string FirstReading { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the psalms, or null.
        /// </summary>
        public string? Psalms { get; set; }

        /// <summary>
        /// Gets or sets the second reading, or null.
        /// </summary>
        public string? SecondReading { get; set; }

        /// <summary>
        /// Gets or sets the alleluia (required, decision D-C8).
        /// </summary>
        public string Alleluia { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gospel (required).
        /// </summary>
        public string Gospel { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the day of special, or null.
        /// </summary>
        public string? DayOfSpecial { get; set; }

        /// <summary>
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The body of the edit reading form (UpdateReading): the identifier of the reading plus the editable columns.
    /// </summary>
    public class LiturgyReadingUpdateDTO: LiturgyReadingDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the reading to change (ParishAcutis.LiturgyReading.LiturgyId).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the reading grid: paging, search (prefix of the title), sort (date, title) and an optional date range. Bound from the query string of
    /// LiturgyReadingController.GetReadings.
    /// </summary>
    public class LiturgyReadingQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the first date of the range (inclusive, yyyy-MM-dd), or null for no lower bound.
        /// </summary>
        public DateOnly? FromDate { get; set; }

        /// <summary>
        /// Gets or sets the last date of the range (inclusive, yyyy-MM-dd), or null for no upper bound.
        /// </summary>
        public DateOnly? ToDate { get; set; }
    }

    /// <summary>
    /// Query of the calendar view: the visible window of dates, both ends included (at most 62 days). Bound from the query string of
    /// LiturgyReadingController.GetCalendar.
    /// </summary>
    public class LiturgyCalendarQueryDTO
    {
        /// <summary>
        /// Gets or sets the first date of the window (inclusive, yyyy-MM-dd).
        /// </summary>
        public DateOnly? From { get; set; }

        /// <summary>
        /// Gets or sets the last date of the window (inclusive, yyyy-MM-dd), not before the first date.
        /// </summary>
        public DateOnly? To { get; set; }
    }
}
