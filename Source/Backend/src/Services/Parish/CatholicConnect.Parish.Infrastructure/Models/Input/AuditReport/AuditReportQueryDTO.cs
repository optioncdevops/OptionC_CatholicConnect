namespace CatholicConnect.Parish.Infrastructure.Models.Input.AuditReport
{
    /// <summary>
    /// Query of the audit report: the years (at most 50, from 1800 to 2200) and the category. The parish is the token's. Bound from the query string of
    /// AuditReportController.GetAuditReport.
    /// </summary>
    public class AuditReportQueryDTO
    {
        /// <summary>Gets or sets the first year of the report.</summary>
        public int FromYear { get; set; }

        /// <summary>Gets or sets the last year of the report (not before the first, at most 49 years after it).</summary>
        public int ToYear { get; set; }

        /// <summary>Gets or sets the category counted (All by default).</summary>
        public AuditReportCategory Category { get; set; } = AuditReportCategory.All;
    }

    /// <summary>
    /// The categories of the audit report (the legacy filter; All was -1 there).
    /// </summary>
    public enum AuditReportCategory
    {
        /// <summary>The four counts.</summary>
        All = 0,

        /// <summary>The families registered (Parish.Family.RegisteredOn).</summary>
        Families = 1,

        /// <summary>The baptisms (Parish.Baptism.BaptismDate).</summary>
        Baptisms = 2,

        /// <summary>The confirmations (Parish.Confirmation.ConfirmationDate).</summary>
        Confirmations = 3,

        /// <summary>The matrimonies (Parish.Matrimony.MarriageDate).</summary>
        Matrimonies = 4
    }
}
