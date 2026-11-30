namespace CatholicConnect.Report.API.Security
{
    /// <summary>
    /// The "ReportPortal" settings of the Report Portal pages (/reports: the report list, the viewer page and their sign-in). The pages answer 404
    /// unless Enabled is true. The sign-in checks an Acutis account in SQL Server (ParishAcutis.usp_Authentication_GetUser), so no password is
    /// ever configured here.
    /// </summary>
    public class ReportPortalSetting
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "ReportPortal";

        /// <summary>Gets or sets a value indicating whether the Report Portal pages exist.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets how long a Report Portal sign-in lasts, in minutes (the token and its cookie expire together).</summary>
        public int SessionMinutes { get; set; } = 60;
    }
}
