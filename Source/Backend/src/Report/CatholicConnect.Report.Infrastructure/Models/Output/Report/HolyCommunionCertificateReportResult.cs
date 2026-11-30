namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One First Holy Communion Certificate: the entry (result set 1 of Parish.usp_Eucharist_Manage ActionId 7) with the parish header of its base class
    /// (result set 2), flattened into one row so the ObjectDataSource of HolyCommunionCertificateReport binds every field by name.
    /// </summary>
    public class HolyCommunionCertificateReportResult: CertificatePersonResult
    {
        /// <summary>Gets or sets the date of the first holy communion.</summary>
        public DateTime EucharistDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation, or null when none was entered.</summary>
        public DateTime? ReconciliationDate { get; set; }
    }
}
