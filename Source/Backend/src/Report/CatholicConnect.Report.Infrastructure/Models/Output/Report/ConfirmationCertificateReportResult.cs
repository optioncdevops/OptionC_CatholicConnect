namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// One Confirmation Certificate: the entry (result set 1 of Parish.usp_Confirmation_Manage ActionId 7) with the parish header of its base class (result set 2),
    /// flattened into one row so the ObjectDataSource of ConfirmationCertificateReport binds every field by name.
    /// </summary>
    public class ConfirmationCertificateReportResult: CertificatePersonResult
    {
        /// <summary>Gets or sets the confirmation name.</summary>
        public string? ConfirmationName { get; set; }

        /// <summary>Gets or sets the date of confirmation.</summary>
        public DateTime ConfirmationDate { get; set; }

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }
    }
}
