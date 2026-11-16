namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the activities (the columns of Parish.Activity, script 085, and the request rules).
    /// </summary>
    public static class ActivityLimits
    {
        /// <summary>The longest title (nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest scope or results text (nvarchar(2000)).</summary>
        public const int TextMaxLength = 2000;

        /// <summary>The longest sponsor (nvarchar(50)).</summary>
        public const int SponsorMaxLength = 50;

        /// <summary>The largest number of participants of one kind (four digits, as the legacy form).</summary>
        public const short ParticipantsMax = 9999;

        /// <summary>The largest expenses (decimal(16,2)).</summary>
        public const decimal ExpensesMax = 99999999999999.99m;

        /// <summary>The most organisers one activity may have.</summary>
        public const int OrganizersMax = 50;

        /// <summary>The longest span of one calendar read, in days (a month view with the days of the weeks around it).</summary>
        public const int CalendarMaxDays = 62;
    }

    /// <summary>
    /// The status of an activity (Parish.Activity.Status, the legacy values; none is "Yet To Start").
    /// </summary>
    public static class ActivityStatus
    {
        /// <summary>Planned.</summary>
        public const byte Planned = 1;

        /// <summary>Cancelled, the last value.</summary>
        public const byte Cancelled = 6;
    }
}
