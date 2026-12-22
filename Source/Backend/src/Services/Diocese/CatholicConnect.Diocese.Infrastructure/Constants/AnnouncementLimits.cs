namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the announcement form: the column sizes of dbo.Announcement and the rules of the legacy form. The validators use them; the frontend mirrors them.
    /// </summary>
    public static class AnnouncementLimits
    {
        /// <summary>The longest announcement title (100 since 2026-12-17, owner request; the column dbo.Announcement.Title stays nvarchar(200)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest announcement text, counted in characters of HTML (the editor's markup included), after the service has cleaned it. The column and the @Content parameter of Diocese.usp_Announcement_Manage (script 698) are nvarchar(max); the limit is the one of the Parish announcement.</summary>
        public const int ContentMaxLength = 20000;

        /// <summary>The most characters of text of an announcement, the tags not counted (the editor's counter; owner request 2026-12-17, QA Communication report 2026-12-18).</summary>
        public const int ContentTextMaxLength = 1000;

        /// <summary>The most audiences one announcement can address (a bounded list of roles and special audiences).</summary>
        public const int MaxAudiences = 100;

        /// <summary>The lowest audience code: -6, the special audiences are -1 to -6 (a positive code is a role).</summary>
        public const int SpecialAudienceMin = -6;

        /// <summary>The highest special audience code: -1 (All).</summary>
        public const int SpecialAudienceMax = -1;
    }
}
