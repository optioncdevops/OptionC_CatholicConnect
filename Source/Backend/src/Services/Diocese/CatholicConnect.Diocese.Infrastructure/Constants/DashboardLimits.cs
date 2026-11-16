namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Sizes of the dashboard cards that the service decides (the birthdays, the jubilees and the 30-day window are decided by Diocese.usp_Dashboard_Get).
    /// </summary>
    public static class DashboardLimits
    {
        /// <summary>The announcements shown on the dashboard (the latest ones the user may see).</summary>
        public const int Announcements = 5;

        /// <summary>The announcements read from the announcement list before the ones that have not started yet are dropped, so a few scheduled ones do not empty the card.</summary>
        public const int AnnouncementCandidates = 10;
    }
}
