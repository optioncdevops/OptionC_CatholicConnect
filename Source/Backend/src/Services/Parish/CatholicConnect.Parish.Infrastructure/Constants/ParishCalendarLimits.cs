namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the Parish Calendar (the columns of Parish.CalendarItem, script 851, and the request rules).
    /// </summary>
    public static class ParishCalendarLimits
    {
        /// <summary>The longest title (nvarchar(150)).</summary>
        public const int TitleMaxLength = 150;

        /// <summary>The longest description (nvarchar(2000)).</summary>
        public const int DescriptionMaxLength = 2000;

        /// <summary>The longest location or venue (nvarchar(150)).</summary>
        public const int LocationMaxLength = 150;

        /// <summary>The longest celebrant or coordinator (nvarchar(100)).</summary>
        public const int CoordinatorMaxLength = 100;

        /// <summary>The longest target audience (nvarchar(100)).</summary>
        public const int AudienceMaxLength = 100;

        /// <summary>The longest span of a single item, in days (CK_CalendarItem_Times).</summary>
        public const int ItemMaxSpanDays = 31;

        /// <summary>The longest span of one calendar read, in days (a month view with the days of the weeks around it).</summary>
        public const int CalendarMaxDays = 62;

        /// <summary>The highest category id (the 16 categories of script 851; the procedure checks that the category is active).</summary>
        public const byte CategoryMax = 16;

        /// <summary>The reminders a person can choose, in minutes before the start (15 minutes, 1 hour, 1 day, 1 week; CK_CalendarItem_Reminder).</summary>
        public static readonly IReadOnlyList<int> ReminderMinutes = [15, 60, 1440, 10080];
    }

    /// <summary>
    /// How a calendar item repeats (Parish.CalendarItem.Recurrence).
    /// </summary>
    public enum CalendarRecurrence: byte
    {
        /// <summary>Once.</summary>
        None = 0,

        /// <summary>Every day.</summary>
        Daily = 1,

        /// <summary>Every week on the weekday of the start.</summary>
        Weekly = 2,

        /// <summary>Every month on the day of the start (a month without that day is skipped).</summary>
        Monthly = 3,

        /// <summary>Every year on the day and month of the start.</summary>
        Yearly = 4
    }

    /// <summary>
    /// The status of a calendar item (Parish.CalendarItem.Status, the activity statuses).
    /// </summary>
    public static class CalendarItemStatus
    {
        /// <summary>Planned, the first value.</summary>
        public const byte Planned = 1;

        /// <summary>Canceled, the last value.</summary>
        public const byte Canceled = 6;
    }
}
