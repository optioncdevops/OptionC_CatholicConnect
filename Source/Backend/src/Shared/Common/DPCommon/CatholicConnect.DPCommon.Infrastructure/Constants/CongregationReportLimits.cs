namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the congregation reports (Religious Congregations RC9, dbo.usp_CongregationReport_Get), shared by the query DTOs and the validators of the Diocese
    /// report (CongregationReportController) and of the portal report (PortalReportController).
    /// </summary>
    public static class CongregationReportLimits
    {
        /// <summary>The window of the assignments ending report when the query gives none, in days from today (the "Ending Soon" window of RC4).</summary>
        public const int DefaultDays = 30;

        /// <summary>The shortest window of the assignments ending report, in days.</summary>
        public const int MinDays = 1;

        /// <summary>The longest window of the assignments ending report, in days (one year).</summary>
        public const int MaxDays = 365;

        /// <summary>The highest congregation type (1 Men, 2 Women).</summary>
        public const int MaxCongregationType = 2;

        /// <summary>The highest value of a report status filter (presence: 1 Present, 2 Withdrawn; away: 1 Away Now, 2 Overdue; assignments: 1 Ending Soon, 2 Overdue).</summary>
        public const int MaxStatus = 2;
    }
}
