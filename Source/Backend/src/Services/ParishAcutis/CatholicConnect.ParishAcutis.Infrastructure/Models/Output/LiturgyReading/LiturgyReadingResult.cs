namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.LiturgyReading
{
    /// <summary>
    /// The columns every liturgy reading output shows: the identifier, the date and the title.
    /// </summary>
    public class LiturgyReadingBaseResult
    {
        /// <summary>
        /// Gets or sets the reading identifier (ParishAcutis.LiturgyReading.LiturgyId).
        /// </summary>
        public int LiturgyId { get; set; }

        /// <summary>
        /// Gets or sets the day of the reading (serialized as yyyy-MM-dd).
        /// </summary>
        public DateOnly LiturgyDate { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string LiturgyTitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// One event of the calendar view: the identifier, the date and the title only (the detail is read by identifier when the event is opened). Mapped by Dapper from
    /// the result of ParishAcutis.usp_LiturgyReading_Manage (ActionId 6); a type of its own, so the calendar read never shares a Dapper setup with the list or the by-id read.
    /// </summary>
    public class LiturgyReadingCalendarResult: LiturgyReadingBaseResult
    {
    }

    /// <summary>
    /// One row of the reading grid: the date, the title and the first reading and the gospel cut to 200 characters (a longer text ends with an ellipsis; the full text is
    /// the by-id read). Mapped by Dapper from result 1 of ParishAcutis.usp_LiturgyReading_Manage (ActionId 5).
    /// </summary>
    public class LiturgyReadingListResult: LiturgyReadingBaseResult
    {
        /// <summary>
        /// Gets or sets the first reading, cut to 200 characters.
        /// </summary>
        public string FirstReading { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gospel, cut to 200 characters.
        /// </summary>
        public string Gospel { get; set; } = string.Empty;
    }

    /// <summary>
    /// One reading with its nine content columns, for the popup and the edit form. Mapped by Dapper from the result of ParishAcutis.usp_LiturgyReading_Manage
    /// (ActionId 4). No audit column and no deleted flag is returned.
    /// </summary>
    public class LiturgyReadingResult: LiturgyReadingBaseResult
    {
        /// <summary>
        /// Gets or sets the first reading.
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
        /// Gets or sets the alleluia.
        /// </summary>
        public string Alleluia { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gospel.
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
    /// The outcome row of the add, update and delete actions of ParishAcutis.usp_LiturgyReading_Manage.
    /// </summary>
    public class LiturgyReadingSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a LiturgyReadingSaveStatus (0 is NotFound, -1 is DateExists).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of ParishAcutis.usp_LiturgyReading_Manage (an add returns the new id when positive).
    /// </summary>
    public enum LiturgyReadingSaveStatus
    {
        /// <summary>A reading that is not deleted already exists for the date.</summary>
        DateExists = -1,

        /// <summary>The reading does not exist (or is already deleted).</summary>
        NotFound = 0,

        /// <summary>The update or delete was done.</summary>
        Done = 1
    }
}
