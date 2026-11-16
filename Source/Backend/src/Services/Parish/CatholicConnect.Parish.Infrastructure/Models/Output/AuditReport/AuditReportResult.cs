namespace CatholicConnect.Parish.Infrastructure.Models.Output.AuditReport
{
    /// <summary>
    /// One year of the audit report (Parish.usp_AuditReport_Yearly): the counts of the live rows of the parish in that year; a category not asked is null.
    /// </summary>
    public class AuditReportYearResult
    {
        /// <summary>Gets or sets the year.</summary>
        public int Year { get; set; }

        /// <summary>Gets or sets the families registered in the year, or null when not asked.</summary>
        public int? Families { get; set; }

        /// <summary>Gets or sets the baptisms of the year, or null when not asked.</summary>
        public int? Baptisms { get; set; }

        /// <summary>Gets or sets the confirmations of the year, or null when not asked.</summary>
        public int? Confirmations { get; set; }

        /// <summary>Gets or sets the matrimonies of the year, or null when not asked.</summary>
        public int? Matrimonies { get; set; }
    }
}
