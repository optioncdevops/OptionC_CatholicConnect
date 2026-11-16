namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the audit report (the rules of Parish.usp_AuditReport_Yearly, script 104).
    /// </summary>
    public static class AuditReportLimits
    {
        /// <summary>The first year a report may start.</summary>
        public const int MinYear = 1800;

        /// <summary>The last year a report may end.</summary>
        public const int MaxYear = 2200;

        /// <summary>The most years in one report.</summary>
        public const int MaxYears = 50;
    }
}
