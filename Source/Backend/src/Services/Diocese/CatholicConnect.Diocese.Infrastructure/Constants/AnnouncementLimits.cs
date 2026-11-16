namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the announcement form: the column sizes of dbo.Announcement and the rules of the legacy form. The validators use them; the frontend mirrors them.
    /// </summary>
    public static class AnnouncementLimits
    {
        /// <summary>The longest announcement title (dbo.Announcement.Title, the legacy form allowed 200).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The longest announcement text. The column is nvarchar(max) (the Parish portal created it); the API holds the plain text to 4,000 characters.</summary>
        public const int ContentMaxLength = 4000;

        /// <summary>The most audiences one announcement can address (a bounded list of roles and special audiences).</summary>
        public const int MaxAudiences = 100;

        /// <summary>The lowest audience code: -6, the special audiences are -1 to -6 (a positive code is a role).</summary>
        public const int SpecialAudienceMin = -6;

        /// <summary>The highest special audience code: -1 (All).</summary>
        public const int SpecialAudienceMax = -1;
    }
}
