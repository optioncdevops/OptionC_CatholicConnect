namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the Today tab (the columns of script 864). The validators are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PrayerTodayLimits
    {
        /// <summary>The longest private intention of a candle (nvarchar(300)).</summary>
        public const int CandleIntentionMaxLength = 300;

        /// <summary>The longest prayer journal entry (nvarchar(1000)).</summary>
        public const int JournalEntryMaxLength = 1000;
    }
}
