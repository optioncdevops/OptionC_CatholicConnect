namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the member novenas (the columns of script 862). The validators are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class NovenaLimits
    {
        /// <summary>The longest intention of a member for a novena (nvarchar(200)).</summary>
        public const int IntentionMaxLength = 200;

        /// <summary>The longest reminder time text ("19:00" is five characters; "19:00:00" is eight).</summary>
        public const int ReminderTimeMaxLength = 8;

        /// <summary>The pattern of a reminder time of day: hours 00 to 23, minutes 00 to 59, optional seconds.</summary>
        public const string ReminderTimePattern = @"^([01]\d|2[0-3]):[0-5]\d(:[0-5]\d)?$";
    }
}
