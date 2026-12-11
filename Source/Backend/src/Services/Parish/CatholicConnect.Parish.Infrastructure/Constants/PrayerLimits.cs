namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the prayer wall (the columns of script 858). The validators are authoritative and the frontend mirrors these values.
    /// </summary>
    public static class PrayerLimits
    {
        /// <summary>The longest "Pray for" text (nvarchar(150)).</summary>
        public const int PrayForMaxLength = 150;

        /// <summary>The longest intention (nvarchar(400) since script 859; the intention itself is optional since script 861).</summary>
        public const int IntentionMaxLength = 400;

        /// <summary>The longest "Posted as" display name (nvarchar(100), script 861).</summary>
        public const int PostedAsMaxLength = 100;
    }
}
